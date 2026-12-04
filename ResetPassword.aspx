<%@ Page Language="C#" AutoEventWireup="true" CodeBehind="ResetPassword.aspx.cs" Inherits="RelayChat.Web.ResetPassword" %>
<!DOCTYPE html>
<html lang="en">
<head runat="server">
    <meta charset="UTF-8" />
    <meta name="viewport" content="width=device-width, initial-scale=1.0" />
    <title>Reset password — Relay Chat</title>
    <link rel="preconnect" href="https://fonts.googleapis.com" />
    <link href="https://fonts.googleapis.com/css2?family=Sora:wght@500;600;700;800&family=Inter:wght@400;500;600;700&family=JetBrains+Mono:wght@400;500;600&display=swap" rel="stylesheet" />
    <link href="https://cdn.jsdelivr.net/npm/bootstrap@5.3.3/dist/css/bootstrap.min.css" rel="stylesheet" />
    <link href="<%=ResolveUrl("~/Content/css/site.css")%>" rel="stylesheet" />
</head>
<body>
<form id="form1" runat="server">
<asp:ScriptManager ID="ScriptManager1" runat="server" />

<div class="auth-shell">
    <div class="auth-visual d-none d-md-flex">
        <div class="grain"></div>
        <div style="position:relative;z-index:1;">
            <div class="d-flex align-items-center gap-2 mb-5">
                <div class="brand-mark"><svg viewBox="0 0 24 24" fill="none"><path d="M4 12c0-1.5 1-2.5 2.5-2.5S9 10.5 9 12s1 2.5 2.5 2.5S14 13.5 14 12s1-2.5 2.5-2.5S19 10.5 19 12" stroke="white" stroke-width="2" stroke-linecap="round"/></svg></div>
                <span class="brand-word fs-4 text-white">Relay Chat</span>
            </div>
            <h1 class="text-white fw-bold mb-3" style="font-size:2rem;max-width:420px;line-height:1.2;">Set a new password and get back to the conversation.</h1>
        </div>
        <div style="position:relative;z-index:1;color:#7E7EA0;font-family:var(--font-mono);font-size:.72rem;">© 2026 Relay Chat</div>
    </div>

    <div class="auth-form-col">
        <div class="auth-form-wrap">
            <div class="d-flex d-md-none align-items-center gap-2 mb-4">
                <div class="brand-mark"><svg viewBox="0 0 24 24" fill="none"><path d="M4 12c0-1.5 1-2.5 2.5-2.5S9 10.5 9 12s1 2.5 2.5 2.5S14 13.5 14 12s1-2.5 2.5-2.5S19 10.5 19 12" stroke="white" stroke-width="2" stroke-linecap="round"/></svg></div>
                <span class="brand-word fs-5">Relay Chat</span>
            </div>

            <!-- Invalid / expired token -->
            <asp:Panel ID="pnlInvalid" runat="server" Visible="false">
                <div class="validation-summary-errors mb-4" role="alert">
                    This reset link is invalid or has expired. <a href="Login.aspx">Request a new one</a>.
                </div>
            </asp:Panel>

            <!-- Reset form (shown when token is valid) -->
            <asp:Panel ID="pnlForm" runat="server" Visible="false">
                <h2 class="font-display fw-bold mb-1" style="font-size:1.6rem;color:var(--ash-800);">Choose a new password</h2>
                <p class="mb-4" style="color:var(--ash-500);font-size:.9rem;">Pick something strong — at least 8 characters with a letter and a number.</p>

                <asp:Panel ID="pnlError" runat="server" Visible="false"
                    CssClass="validation-summary-errors mb-3" role="alert">
                    <asp:Literal ID="litError" runat="server" />
                </asp:Panel>

                <div class="mb-3">
                    <label class="field-label" for="<%= txtNewPassword.ClientID %>">New password</label>
                    <div class="input-wrap">
                        <span class="field-icon"><svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><rect x="3" y="11" width="18" height="11" rx="2"/><path d="M7 11V7a5 5 0 0 1 10 0v4"/></svg></span>
                        <asp:TextBox ID="txtNewPassword" runat="server" CssClass="field-input"
                            TextMode="Password" placeholder="At least 8 characters" MaxLength="128" />
                    </div>
                    <asp:RequiredFieldValidator ID="rfvNewPassword" runat="server"
                        ControlToValidate="txtNewPassword"
                        ErrorMessage="Enter a new password."
                        Display="Dynamic" CssClass="val-error"
                        ValidationGroup="ResetGroup" />
                    <asp:RegularExpressionValidator ID="revNewPassword" runat="server"
                        ControlToValidate="txtNewPassword"
                        ValidationExpression="^(?=.*[A-Za-z])(?=.*\d).{8,}$"
                        ErrorMessage="Password must be at least 8 characters with a letter and a number."
                        Display="Dynamic" CssClass="val-error"
                        ValidationGroup="ResetGroup" />
                </div>

                <div class="mb-4">
                    <label class="field-label" for="<%= txtConfirmPassword.ClientID %>">Confirm password</label>
                    <div class="input-wrap">
                        <span class="field-icon"><svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><rect x="3" y="11" width="18" height="11" rx="2"/><path d="M7 11V7a5 5 0 0 1 10 0v4"/></svg></span>
                        <asp:TextBox ID="txtConfirmPassword" runat="server" CssClass="field-input"
                            TextMode="Password" placeholder="Re-enter password" MaxLength="128" />
                    </div>
                    <asp:RequiredFieldValidator ID="rfvConfirmPassword" runat="server"
                        ControlToValidate="txtConfirmPassword"
                        ErrorMessage="Please confirm your password."
                        Display="Dynamic" CssClass="val-error"
                        ValidationGroup="ResetGroup" />
                    <asp:CompareValidator ID="cvPasswords" runat="server"
                        ControlToValidate="txtConfirmPassword"
                        ControlToCompare="txtNewPassword"
                        ErrorMessage="Passwords don't match."
                        Display="Dynamic" CssClass="val-error"
                        ValidationGroup="ResetGroup" />
                </div>

                <asp:Button ID="btnReset" runat="server" Text="Set new password"
                    CssClass="btn-signal w-100" style="padding:.75rem;"
                    OnClick="btnReset_Click" ValidationGroup="ResetGroup" />
            </asp:Panel>

            <!-- Success state -->
            <asp:Panel ID="pnlSuccess" runat="server" Visible="false" CssClass="text-center">
                <div style="width:60px;height:60px;border-radius:50%;background:var(--pulse-100);display:flex;align-items:center;justify-content:center;margin:0 auto 1.25rem;">
                    <svg width="28" height="28" viewBox="0 0 24 24" fill="none" stroke="var(--pulse-500)" stroke-width="2.5"><path d="M20 6 9 17l-5-5"/></svg>
                </div>
                <h2 class="font-display fw-bold mb-2" style="font-size:1.4rem;">Password updated!</h2>
                <p style="color:var(--ash-500);margin-bottom:1.5rem;">You can now sign in with your new password.</p>
                <a href="Login.aspx" class="btn-signal w-100" style="padding:.75rem;">Go to sign in</a>
            </asp:Panel>
        </div>
    </div>
</div>

</form>
<script src="https://cdn.jsdelivr.net/npm/bootstrap@5.3.3/dist/js/bootstrap.bundle.min.js"></script>
</body>
</html>
