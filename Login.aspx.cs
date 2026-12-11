using System;
using System.Linq;
using System.Net;
using System.Net.Mail;
using System.Web.Configuration;
using System.Web.Security;
using System.Web.UI;
using RelayChat.Web.Common;
using RelayChat.Web.Data;
using RelayChat.Web.Models;

namespace RelayChat.Web
{
    /// <summary>
    /// Login page. Inherits BasePage for AuthService composition.
    /// All field-level validation is handled by ASP.NET validator controls
    /// in the markup; this code-behind only handles the business logic.
    /// </summary>
    public partial class Login : BasePage
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            if (User.Identity.IsAuthenticated)
                Response.Redirect("~/Chat.aspx", true);
        }

        protected void btnLogin_Click(object sender, EventArgs e)
        {
            // Validators already ran — only proceed if page is valid
            if (!Page.IsValid) return;

            pnlError.Visible = false;

            var result = AuthService.Login(
                txtIdentifier.Text.Trim(),
                txtPassword.Text);

            if (!result.Succeeded)
            {
                ShowBannerError(pnlError, litError, result.Error);
                return;
            }

            Session["PresenceUserId"] = result.User.UserId;
            new Data.Repositories.UserPresenceRepository().SetSessionStatus(
                result.User.UserId, Session.SessionID, Request.UserHostAddress, true);
            bool persistent = chkRemember.Checked;
            FormsAuthentication.SetAuthCookie(result.User.Username, persistent);

            string returnUrl = Request.QueryString["ReturnUrl"];
            if (!string.IsNullOrEmpty(returnUrl))
                Response.Redirect(returnUrl, true);
            else
                Response.Redirect("~/Chat.aspx", true);
        }

        protected void btnSendReset_Click(object sender, EventArgs e)
        {
            if (!Page.IsValid) return;

            string email = txtResetEmail.Text.Trim().ToLower();

            // Always show success — never confirm whether the email exists (prevents enumeration)
            pnlResetSuccess.Visible = true;

            // Look up the user
            var userRepo = new Data.Repositories.UserRepository();
            var user = userRepo.GetByUsernameOrEmail(email);
            if (user == null || user.IsSuspended) return;

            // Generate a cryptographically random token
            byte[] buf = new byte[32];
            using (var rng = new System.Security.Cryptography.RNGCryptoServiceProvider())
                rng.GetBytes(buf);
            string token = Convert.ToBase64String(buf)
                .Replace("+", "-").Replace("/", "_").Replace("=", "");

            // Persist it (invalidate any existing unexpired tokens for this user first)
            using (var db = new Data.RelayChatDbContext())
            {
                var old = db.PasswordResetTokens
                    .Where(t => t.UserId == user.UserId && !t.Used && t.ExpiresAt > DateTime.UtcNow)
                    .ToList();
                foreach (var t in old) t.Used = true;

                db.PasswordResetTokens.Add(new Models.PasswordResetToken
                {
                    UserId    = user.UserId,
                    Token     = token,
                    CreatedAt = DateTime.UtcNow,
                    ExpiresAt = DateTime.UtcNow.AddHours(1),
                    Used      = false
                });
                db.SaveChanges();
            }

            // Build reset URL
            string baseUrl  = System.Web.Configuration.WebConfigurationManager
                                  .AppSettings["AppBaseUrl"] ?? Request.Url.GetLeftPart(System.UriPartial.Authority);
            string resetUrl = $"{baseUrl.TrimEnd('/')}/ResetPassword.aspx?t={Uri.EscapeDataString(token)}";

            // Send email if SMTP is configured
            bool smtpEnabled = string.Equals(
                System.Web.Configuration.WebConfigurationManager.AppSettings["SmtpEnabled"],
                "true", StringComparison.OrdinalIgnoreCase);

            if (smtpEnabled)
            {
                try
                {
                    string host     = System.Web.Configuration.WebConfigurationManager.AppSettings["SmtpHost"];
                    int    port     = int.Parse(System.Web.Configuration.WebConfigurationManager.AppSettings["SmtpPort"] ?? "587");
                    bool   useSsl   = string.Equals(System.Web.Configuration.WebConfigurationManager.AppSettings["SmtpUseSsl"], "true", StringComparison.OrdinalIgnoreCase);
                    string smtpUser = System.Web.Configuration.WebConfigurationManager.AppSettings["SmtpUser"];
                    string smtpPass = System.Web.Configuration.WebConfigurationManager.AppSettings["SmtpPassword"];
                    string fromName = System.Web.Configuration.WebConfigurationManager.AppSettings["SmtpFromName"] ?? "Relay Chat";

                    var msg = new MailMessage
                    {
                        From       = new MailAddress(smtpUser, fromName),
                        Subject    = "Reset your Relay Chat password",
                        IsBodyHtml = true,
                        Body       = $@"<p>Hi {System.Net.WebUtility.HtmlEncode(user.DisplayName)},</p>
<p>Click the link below to reset your password. It expires in 1 hour.</p>
<p><a href=""{resetUrl}"">{resetUrl}</a></p>
<p>If you didn't request this, ignore this email — your password won't change.</p>
<p>— Relay Chat</p>"
                    };
                    msg.To.Add(user.Email);

                    using (var smtp = new SmtpClient(host, port))
                    {
                        smtp.EnableSsl   = useSsl;
                        smtp.Credentials = new NetworkCredential(smtpUser, smtpPass);
                        smtp.Send(msg);
                    }
                }
                catch
                {
                    // Swallow — user still sees success message; log in production
                }
            }
        }
    }
}
