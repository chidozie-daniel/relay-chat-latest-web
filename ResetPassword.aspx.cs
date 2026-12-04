using System;
using System.Linq;
using System.Net;
using System.Net.Mail;
using System.Web.Configuration;
using System.Web.Security;
using System.Web.UI;
using RelayChat.Web.Data;
using RelayChat.Web.Data.Repositories;
using RelayChat.Web.Models;
using RelayChat.Web.Services;

namespace RelayChat.Web
{
    public partial class ResetPassword : Page
    {
        private string _token;

        protected void Page_Load(object sender, EventArgs e)
        {
            if (User.Identity.IsAuthenticated)
            {
                Response.Redirect("~/Chat.aspx", true);
                return;
            }

            _token = (Request.QueryString["t"] ?? "").Trim();

            if (!IsPostBack)
            {
                ValidateAndShowForm();
            }
        }

        private PasswordResetToken LoadToken()
        {
            if (string.IsNullOrEmpty(_token)) return null;
            using (var db = new RelayChatDbContext())
            {
                return db.PasswordResetTokens
                    .Include("User")
                    .FirstOrDefault(t =>
                        t.Token == _token &&
                        !t.Used &&
                        t.ExpiresAt > DateTime.UtcNow);
            }
        }

        private void ValidateAndShowForm()
        {
            var entry = LoadToken();
            if (entry == null)
            {
                pnlInvalid.Visible = true;
                pnlForm.Visible    = false;
                pnlSuccess.Visible = false;
            }
            else
            {
                pnlForm.Visible    = true;
                pnlInvalid.Visible = false;
                pnlSuccess.Visible = false;
            }
        }

        protected void btnReset_Click(object sender, EventArgs e)
        {
            if (!Page.IsValid) return;

            _token = (Request.QueryString["t"] ?? "").Trim();
            var entry = LoadToken();

            if (entry == null)
            {
                pnlForm.Visible    = false;
                pnlInvalid.Visible = true;
                return;
            }

            string newPassword = txtNewPassword.Text;
            var hasher = new Pbkdf2PasswordHasher();

            // Update password
            using (var db = new RelayChatDbContext())
            {
                var user = db.Users.Find(entry.UserId);
                if (user == null) { pnlInvalid.Visible = true; pnlForm.Visible = false; return; }

                user.PasswordHash = hasher.HashPassword(newPassword);

                // Mark token used and invalidate all other reset tokens for this user
                var allTokens = db.PasswordResetTokens
                    .Where(t => t.UserId == entry.UserId && !t.Used)
                    .ToList();
                foreach (var t in allTokens) t.Used = true;

                db.SaveChanges();
            }

            pnlForm.Visible    = false;
            pnlInvalid.Visible = false;
            pnlSuccess.Visible = true;
        }
    }
}
