<%@ Page Language="C#" AutoEventWireup="true" CodeBehind="Chat.aspx.cs" Inherits="RelayChat.Web.Chat" %>
<!DOCTYPE html>
<html lang="en">
<head runat="server">
    <meta charset="UTF-8" />
    <meta name="viewport" content="width=device-width, initial-scale=1.0" />
    <title>Relay Chat</title>
    <link rel="preconnect" href="https://fonts.googleapis.com" />
    <link href="https://fonts.googleapis.com/css2?family=Sora:wght@500;600;700;800&family=Inter:wght@400;500;600;700&family=JetBrains+Mono:wght@400;500;600&display=swap" rel="stylesheet" />
    <link href="https://cdn.jsdelivr.net/npm/bootstrap@5.3.3/dist/css/bootstrap.min.css" rel="stylesheet" />
    <link href="<%=ResolveUrl("~/Content/css/site.css")%>" rel="stylesheet" />
</head>
<body>
<form id="form1" runat="server">
<asp:ScriptManager ID="ScriptManager1" runat="server" EnablePartialRendering="true" />

<!-- Hidden fields for passing server data to JS -->
<asp:HiddenField ID="hfCurrentUserId"       runat="server" />
<asp:HiddenField ID="hfCurrentUserName"     runat="server" />
<asp:HiddenField ID="hfCurrentUserInitials" runat="server" />
<asp:HiddenField ID="hfCurrentUserColor"    runat="server" />
<asp:HiddenField ID="hfCurrentUserRole"     runat="server" />
<asp:HiddenField ID="hfSelectedConvoType"   runat="server" EnableViewState="false" />
<asp:HiddenField ID="hfSelectedConvoId"     runat="server" EnableViewState="false" />
<asp:HiddenField ID="hfUserSettings"        runat="server" />
<!-- Hidden postback button — triggered by JS selectConvo() to load a conversation -->
<asp:Button ID="btnLoadConvo"           runat="server" style="display:none;" OnClick="btnLoadConvo_Click"           CausesValidation="false" />
<!-- Hidden postback button — triggered by JS postReaction() -->
<asp:Button ID="btnReact"               runat="server" style="display:none;" OnClick="btnReact_Click"               CausesValidation="false" />
<!-- Hidden postback button — triggered by JS openThread() -->
<asp:Button ID="btnLoadThread"          runat="server" style="display:none;" OnClick="btnLoadThread_Click"          CausesValidation="false" />
<!-- Hidden postback button — triggered by JS deleteMessage() -->
<asp:Button ID="btnDeleteMsg"           runat="server" style="display:none;" OnClick="btnDeleteMsg_Click"           CausesValidation="false" />
<!-- Hidden postback button — triggered by JS editMessage() -->
<asp:Button ID="btnEditMsg"             runat="server" style="display:none;" OnClick="btnEditMsg_Click"             CausesValidation="false" />
<!-- Hidden postback button — triggered by JS pinMessage() -->
<asp:Button ID="btnPinMsg"              runat="server" style="display:none;" OnClick="btnPinMsg_Click"              CausesValidation="false" />
<!-- Hidden postback button — triggered by JS flagMessage() -->
<asp:Button ID="btnFlagMsg"             runat="server" style="display:none;" OnClick="btnFlagMsg_Click"             CausesValidation="false" />
<!-- Hidden postback button — triggered by JS blockUser() -->
<asp:Button ID="btnBlockUser"           runat="server" style="display:none;" OnClick="btnBlockUser_Click"           CausesValidation="false" />
<!-- Hidden postback button — triggered by JS inviteToChannel() -->
<asp:Button ID="btnInviteToChannel"     runat="server" style="display:none;" OnClick="btnInviteToChannel_Click"     CausesValidation="false" />
<!-- Hidden postback button — triggered by JS addChannelMember() (owner only) -->
<asp:Button ID="btnAddChannelMember"    runat="server" style="display:none;" OnClick="btnAddChannelMember_Click"    CausesValidation="false" />
<!-- Hidden postback button — triggered by JS removeChannelMember() -->
<asp:Button ID="btnRemoveChannelMember" runat="server" style="display:none;" OnClick="btnRemoveChannelMember_Click" CausesValidation="false" />
<asp:Button ID="btnHideConversation"    runat="server" style="display:none;" OnClick="btnHideConversation_Click" CausesValidation="false" />
<asp:Button ID="btnLeaveChannel"       runat="server" style="display:none;" OnClick="btnLeaveChannel_Click" CausesValidation="false" />
<asp:Button ID="btnTransferChannelOwner" runat="server" style="display:none;" OnClick="btnTransferChannelOwner_Click" CausesValidation="false" />
<asp:LinkButton ID="btnMarkAllRead"     runat="server" style="display:none;" OnClick="btnMarkAllRead_Click"         CausesValidation="false" />
<asp:Button ID="btnUpdatePresence"      runat="server" style="display:none;" OnClick="btnUpdatePresence_Click"      CausesValidation="false" />
<asp:Button ID="btnSaveUserSettings"    runat="server" style="display:none;" OnClick="btnSaveUserSettings_Click"    CausesValidation="false" />

<div class="app-shell">

  <!-- ── RAIL (sidebar) ────────────────────────────────────────────── -->
  <aside class="rail" id="rail">
    <div class="rail-head">
      <div class="rail-head-top">
        <div class="brand-mark">
          <svg viewBox="0 0 24 24" fill="none"><path d="M4 12c0-1.5 1-2.5 2.5-2.5S9 10.5 9 12s1 2.5 2.5 2.5S14 13.5 14 12s1-2.5 2.5-2.5S19 10.5 19 12" stroke="white" stroke-width="2" stroke-linecap="round"/></svg>
        </div>
        <span class="brand-word text-white fs-5 flex-grow-1">Relay</span>
        <div class="position-relative">
          <button type="button" class="icon-btn-dark" id="notifBtn" aria-label="Notifications">
            <svg width="17" height="17" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><path d="M18 8a6 6 0 1 0-12 0c0 7-3 9-3 9h18s-3-2-3-9"/><path d="M13.73 21a2 2 0 0 1-3.46 0"/></svg>
            <span id="notifDot" style="position:absolute;top:5px;right:5px;width:7px;height:7px;border-radius:50%;background:var(--signal-500);border:1.5px solid var(--ink-950);display:none;"></span>
          </button>
        </div>
        <button type="button" class="icon-btn-dark" id="newConvoBtn" aria-label="New conversation"
            data-bs-toggle="modal" data-bs-target="#newConvoModal">
          <svg width="17" height="17" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2"><path d="M12 5v14M5 12h14"/></svg>
        </button>
      </div>

      <!-- Search -->
      <div class="rail-search">
        <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><circle cx="11" cy="11" r="7"/><path d="m21 21-4.3-4.3"/></svg>
        <input id="railSearch" placeholder="Search conversations…" />
      </div>

      <!-- Filter tabs -->
      <div class="rail-tabs">
        <button type="button" class="rail-tab active" data-filter="all">All</button>
        <button type="button" class="rail-tab" data-filter="direct">DMs</button>
        <button type="button" class="rail-tab" data-filter="channels">Channels</button>
        <button type="button" class="rail-tab" data-filter="unread">Unread</button>
      </div>
    </div>

    <!-- Conversation list — rendered server-side, refreshed via UpdatePanel -->
    <asp:UpdatePanel ID="upRail" runat="server" UpdateMode="Conditional">
      <ContentTemplate>
        <div class="rail-list thin-scroll" id="railList">
          <div class="rail-section" id="railSectionPinned" data-section="pinned" style="display:none;">
            <div class="rail-section-label" style="cursor:default;">Pinned</div>
            <div id="pinnedList"></div>
          </div>
          <div class="rail-section" id="railSectionDMs" data-section="dms">
            <button type="button" class="rail-section-label" onclick="toggleRailSection('dms')">
              <svg class="chev" width="10" height="10" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="3"><path d="M9 18l6-6-6-6"/></svg>
              Direct Messages
            </button>
            <asp:Repeater ID="rptDMs" runat="server" OnItemCommand="rptDMs_ItemCommand">
            <ItemTemplate>
              <button class="rail-item <%# (int)Eval("ConversationId") == SelectedConversationId && !IsChannel ? "active" : "" %>"
                data-id="dm_<%# Eval("ConversationId") %>"
                data-type="dm"
                data-unread="<%# Eval("UnreadCount") %>"
                onclick="selectConvo('dm', <%# Eval("ConversationId") %>); return false;">
                <div class="avatar-wrap">
                  <div class="avatar" style="width:36px;height:36px;background:<%# Eval("OtherUserColor") %>;font-size:.85rem;">
                    <%# Eval("OtherUserInitials") %>
                  </div>
                  <span class="presence <%# (bool)Eval("OtherUser.IsOnline") ? "online" : "offline" %>"></span>
                </div>
                <div class="meta">
                  <div class="meta-top">
                    <span class="name"><%# System.Web.HttpUtility.HtmlEncode(Eval("OtherUser.DisplayName").ToString()) %></span>
                    <span class="time"><%# Eval("LastMessageTime") %></span>
                  </div>
                  <div class="preview-row">
                    <span class="preview"><%# System.Web.HttpUtility.HtmlEncode(Eval("LastMessagePreview").ToString()) %></span>
                    <%# (int)Eval("UnreadCount") > 0 ? "<span class=\"unread-pill\">" + Eval("UnreadCount") + "</span>" : "" %>
                  </div>
                </div>
              </button>
            </ItemTemplate>
          </asp:Repeater>
          </div>

          <div class="rail-section" id="railSectionChannels" data-section="channels">
            <button type="button" class="rail-section-label" onclick="toggleRailSection('channels')">
              <svg class="chev" width="10" height="10" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="3"><path d="M9 18l6-6-6-6"/></svg>
              Channels
            </button>
            <asp:Repeater ID="rptChannels" runat="server" OnItemCommand="rptChannels_ItemCommand">
            <ItemTemplate>
              <button class="rail-item <%# (int)Eval("ChannelId") == SelectedChannelId && IsChannel ? "active" : "" %>"
                data-id="ch_<%# Eval("ChannelId") %>"
                data-type="channel"
                data-unread="<%# Eval("UnreadCount") %>"
                onclick="selectConvo('channel', <%# Eval("ChannelId") %>); return false;">
                <div class="channel-icon"><%# Eval("Icon") %></div>
                <div class="meta">
                  <div class="meta-top">
                    <span class="name">#<%# System.Web.HttpUtility.HtmlEncode(Eval("Name").ToString()) %></span>
                    <span class="time"><%# Eval("LastMessageTime") %></span>
                  </div>
                  <div class="preview-row">
                    <span class="preview"><%# System.Web.HttpUtility.HtmlEncode(Eval("LastMessagePreview").ToString()) %></span>
                    <%# (int)Eval("UnreadCount") > 0 ? "<span class=\"unread-pill\">" + Eval("UnreadCount") + "</span>" : "" %>
                  </div>
                </div>
              </button>
            </ItemTemplate>
          </asp:Repeater>
          </div>
          <div class="d-none" id="railEmptyState"></div>
        </div>
      </ContentTemplate>
      <Triggers>
        <asp:AsyncPostBackTrigger ControlID="btnLoadConvo" EventName="Click" />
        <asp:AsyncPostBackTrigger ControlID="btnSend"      EventName="Click" />
      </Triggers>
    </asp:UpdatePanel>

    <!-- Rail footer -->
    <div class="rail-foot">
      <div class="avatar-wrap">
        <asp:Literal ID="litFooterAvatar" runat="server" />
        <span class="presence online"></span>
      </div>
      <div class="flex-grow-1" style="min-width:0;">
        <div class="name"><asp:Literal ID="litFooterName" runat="server" /></div>
        <div class="status-text">● Active</div>
      </div>
      <asp:HyperLink ID="lnkAdmin" runat="server" NavigateUrl="~/Admin/AdminDashboard.aspx"
          CssClass="icon-btn-dark" title="Admin dashboard" aria-label="Open administrator dashboard" Visible="false">
        <svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><path d="M12 22s8-4 8-10V5l-8-3-8 3v7c0 6 8 10 8 10Z"/></svg>
      </asp:HyperLink>
      <button type="button" class="icon-btn-dark" title="Settings"
          data-bs-toggle="modal" data-bs-target="#settingsModal">
        <svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><circle cx="12" cy="12" r="3"/><path d="M19.4 15a1.65 1.65 0 0 0 .33 1.82l.06.06a2 2 0 1 1-2.83 2.83l-.06-.06a1.65 1.65 0 0 0-1.82-.33 1.65 1.65 0 0 0-1 1.51V21a2 2 0 0 1-4 0v-.09A1.65 1.65 0 0 0 9 19.4a1.65 1.65 0 0 0-1.82.33l-.06.06a2 2 0 1 1-2.83-2.83l.06-.06A1.65 1.65 0 0 0 4.6 9a1.65 1.65 0 0 0-1.51-1H3a2 2 0 0 1 0-4h.09A1.65 1.65 0 0 0 4.6 9"/></svg>
      </button>
      <asp:LinkButton ID="btnLogout" runat="server" CssClass="icon-btn-dark" title="Log out"
          OnClick="btnLogout_Click" CausesValidation="false" style="background:none;border:none;">
        <svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><path d="M9 21H5a2 2 0 0 1-2-2V5a2 2 0 0 1 2-2h4"/><path d="M16 17l5-5-5-5"/><path d="M21 12H9"/></svg>
      </asp:LinkButton>
    </div>
  </aside>

  <!-- ── CONVERSATION COLUMN ───────────────────────────────────────── -->
  <section class="convo-col" id="convoCol">

    <!-- Reconnect banner (cosmetic) -->
    <div class="conn-banner" id="connBanner"></div>

    <!-- Conversation header -->
    <div class="convo-head" id="convoHead">
      <button class="icon-btn back-btn" id="backBtn" aria-label="Back">
        <svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2"><path d="M19 12H5M12 19l-7-7 7-7"/></svg>
      </button>
      <div class="avatar-wrap on-paper" id="convoAvatarWrap"></div>
      <div class="flex-grow-1" style="min-width:0;">
        <div class="title" id="convoTitle">Select a conversation</div>
        <div class="subtitle" id="convoSubtitle">Choose a DM or channel to get started</div>
      </div>
      <div id="convoActions" class="d-flex align-items-center gap-1">
        <!-- Populated by JS once a conversation is selected -->
      </div>
    </div>

    <!-- In-conversation search bar (hidden until toggled) -->
    <div class="px-3 py-2 bg-white border-bottom d-none" id="inConvoSearchBar" style="border-color:var(--line) !important;">
      <div class="input-wrap">
        <span class="field-icon"><svg width="15" height="15" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><circle cx="11" cy="11" r="7"/><path d="m21 21-4.3-4.3"/></svg></span>
        <input id="inConvoSearchInput" class="field-input" placeholder="Search this conversation…" style="padding-top:.5rem;padding-bottom:.5rem;" />
      </div>
    </div>

    <!-- Message area — UpdatePanel for auto-refresh -->
    <asp:UpdatePanel ID="upMessages" runat="server" UpdateMode="Conditional">
      <ContentTemplate>
        <asp:Timer ID="tmrRefresh" runat="server" Interval="3000" OnTick="tmrRefresh_Tick" Enabled="false" />
        <div class="msg-scroll thin-scroll" id="msgScroll">
          <asp:Repeater ID="rptMessages" runat="server">
            <HeaderTemplate>
              <div class="date-sep"><div class="line"></div><span>Today</span><div class="line"></div></div>
            </HeaderTemplate>
            <ItemTemplate>
              <div class="msg-row <%# (bool)Eval("IsOwn") ? "own" : "" %> <%# (bool)Eval("IsTight") ? "tight" : "" %>" data-msg-id="<%# Eval("MessageId") %>">
                <!-- Hover action bar -->
                <%# (bool)Eval("IsDeleted") ? "" : BuildHoverBar((int)Eval("MessageId"), (bool)Eval("IsOwn")) %>
                <!-- Avatar (other users only) / spacer for tight groups -->
                <%# (bool)Eval("IsOwn") ? "" : ((bool)Eval("IsTight") ? "<div class=\"spacer-avatar\"></div>" : "<div class=\"avatar\" style=\"width:30px;height:30px;background:" + Eval("SenderColor") + ";font-size:.7rem;flex-shrink:0;\">" + Eval("SenderInitials") + "</div>") %>
                <div class="msg-col">
                  <%# ((bool)Eval("IsOwn") || (bool)Eval("IsTight")) ? "" : "<div class=\"msg-sender\">" + System.Web.HttpUtility.HtmlEncode(Eval("SenderName").ToString()) + "</div>" %>
                  <div class="bubble <%# (bool)Eval("IsDeleted") ? "msg-deleted" : "" %>">
                    <%# System.Web.HttpUtility.HtmlEncode(Eval("DisplayBody").ToString()) %>
                    <%# (bool)Eval("IsEdited") && !(bool)Eval("IsDeleted") ? "<span class=\"msg-edited-label\">(edited)</span>" : "" %>
                  </div>
                  <%# (string)Eval("AttachmentHtml") %>
                  <!-- Thread link -->
                  <%# (int)Eval("ReplyCount") > 0 ? BuildThreadLink((int)Eval("MessageId"), (int)Eval("ReplyCount")) : "" %>
                  <!-- Reactions row -->
                  <%# (bool)Eval("IsDeleted") ? "" : BuildReactionsHtml((int)Eval("MessageId")) %>
                  <div class="msg-foot">
                    <span class="t"><%# Eval("FormattedTime") %></span>
                    <%# (bool)Eval("IsOwn") ? "<span class=\"msg-read-tick\">" + BuildReadTick((bool)Eval("IsRead")) + "</span>" : "" %>
                  </div>
                </div>
              </div>
            </ItemTemplate>
          </asp:Repeater>
          <!-- Empty conversation state (toggled by JS) -->
          <div class="empty-state" id="noMessagesState" style="display:none;min-height:240px;">
            <div class="ico-wrap"><svg width="26" height="26" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><path d="M21 15a2 2 0 0 1-2 2H7l-4 4V5a2 2 0 0 1 2-2h14a2 2 0 0 1 2 2z"/></svg></div>
            <p style="color:var(--ash-800);font-weight:600;font-size:.95rem;margin-bottom:.25rem;">No messages yet</p>
            <p style="color:var(--ash-500);font-size:.85rem;">Say hello to start the conversation.</p>
          </div>
          <!-- Typing indicator placeholder (shown/hidden by JS) -->
          <div id="typingRow" style="display:none;" class="msg-row">
            <div class="typing-bubble"><i></i><i></i><i></i></div>
          </div>
          <!-- In-conversation search: no matches -->
          <div class="empty-state d-none" id="searchEmptyState" style="min-height:200px;">
            <div class="ico-wrap"><svg width="26" height="26" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><circle cx="11" cy="11" r="7"/><path d="m21 21-4.3-4.3"/></svg></div>
            <p style="color:var(--ash-500);font-size:.9rem;">No messages match your search.</p>
          </div>
        </div>
      </ContentTemplate>
      <Triggers>
        <asp:AsyncPostBackTrigger ControlID="btnLoadConvo" EventName="Click" />
        <asp:AsyncPostBackTrigger ControlID="btnSend"      EventName="Click" />
      </Triggers>
    </asp:UpdatePanel>

    <!-- Message composer -->
    <div class="composer-wrap" id="composerWrap" style="display:none;">
      <div class="composer">
        <div class="composer-toolbar">
          <button type="button" class="icon-btn" title="Bold" data-fmt="bold"><svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.4"><path d="M6 4h8a4 4 0 0 1 0 8H6zM6 12h9a4 4 0 0 1 0 8H6z"/></svg></button>
          <button type="button" class="icon-btn" title="Italic" data-fmt="italic"><svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.4"><line x1="19" y1="4" x2="10" y2="4"/><line x1="14" y1="20" x2="5" y2="20"/><line x1="15" y1="4" x2="9" y2="20"/></svg></button>
          <button type="button" class="icon-btn" title="Code" data-fmt="code"><svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2"><polyline points="16 18 22 12 16 6"/><polyline points="8 6 2 12 8 18"/></svg></button>
          <button type="button" class="icon-btn" title="Link" data-fmt="link"><svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2"><path d="M10 13a5 5 0 0 0 7.54.54l3-3a5 5 0 0 0-7.07-7.07l-1.72 1.71"/><path d="M14 11a5 5 0 0 0-7.54-.54l-3 3a5 5 0 0 0 7.07 7.07l1.71-1.71"/></svg></button>
          <div style="width:1px;height:16px;background:var(--line);margin:0 .3rem;"></div>
          <button type="button" class="icon-btn" title="Attach file" id="attachBtn">
            <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2"><path d="m21.44 11.05-9.19 9.19a6 6 0 0 1-8.49-8.49l9.19-9.19a4 4 0 0 1 5.66 5.66l-9.2 9.19a2 2 0 0 1-2.83-2.83l8.49-8.48"/></svg>
          </button>
          <!-- Hidden file input — triggered by attachBtn click -->
          <input type="file" id="fileInput" style="display:none;"
                 accept=".jpg,.jpeg,.png,.gif,.webp,.svg,.pdf,.doc,.docx,.xls,.xlsx,.ppt,.pptx,.txt,.md,.csv,.zip,.7z,.tar,.gz"
                 onchange="uploadFile(this)" />
          <!-- Upload progress bar (hidden until upload starts) -->
          <div id="uploadProgress" style="display:none;position:absolute;bottom:0;left:0;right:0;height:3px;background:var(--paper-100);border-radius:0 0 var(--r-lg) var(--r-lg);overflow:hidden;">
            <div id="uploadProgressBar" style="height:100%;width:0;background:linear-gradient(90deg,var(--signal-500),var(--pulse-400));transition:width .2s;"></div>
          </div>
        </div>
        <asp:UpdatePanel ID="upComposer" runat="server" UpdateMode="Conditional">
          <ContentTemplate>
            <asp:TextBox ID="txtMessage" runat="server" TextMode="MultiLine"
                placeholder="Message…" Rows="1"
                style="width:100%;border:none;outline:none;resize:none;padding:.6rem .95rem;font-size:.88rem;font-family:inherit;color:var(--ash-800);max-height:120px;display:block;background:transparent;" />
            <div class="composer-bottom">
              <div class="d-flex gap-1" style="position:relative;">
                <button type="button" class="icon-btn" id="emojiBtn" title="Emoji">
                  <svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><circle cx="12" cy="12" r="10"/><path d="M8 14s1.5 2 4 2 4-2 4-2"/><line x1="9" y1="9" x2="9.01" y2="9"/><line x1="15" y1="9" x2="15.01" y2="9"/></svg>
                </button>
                <!-- Emoji picker popup -->
                <div class="emoji-pop d-none" id="emojiPop">
                  <div class="emoji-cat-tabs" id="emojiCatTabs"></div>
                  <div class="emoji-grid" id="emojiGrid"></div>
                </div>
                <button type="button" class="icon-btn" id="voiceBtn" title="Voice message">
                  <svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><path d="M12 1a3 3 0 0 0-3 3v8a3 3 0 0 0 6 0V4a3 3 0 0 0-3-3Z"/><path d="M19 10v2a7 7 0 0 1-14 0v-2M12 19v3"/></svg>
                </button>
              </div>
              <asp:Button ID="btnSend" runat="server" Text="Send ➤"
                  CssClass="btn-signal" style="padding:.5rem 1.1rem;font-size:.83rem;"
                  OnClick="btnSend_Click" ValidationGroup="MessageGroup" />
            </div>
          </ContentTemplate>
        </asp:UpdatePanel>
        <asp:RequiredFieldValidator ID="rfvMessage" runat="server"
            ControlToValidate="txtMessage"
            ErrorMessage="Type a message first."
            Display="Dynamic" CssClass="val-error px-3 pb-2"
            ValidationGroup="MessageGroup" />
      </div>
      <p class="text-center mt-1" style="font-size:.68rem;color:var(--ash-400);font-family:var(--font-mono);">Enter to send · Shift+Enter for new line</p>
    </div>
  </section>

  <!-- ── RIGHT INFO PANEL ──────────────────────────────────────────── -->
  <aside class="info-panel" id="infoPanel">
    <asp:UpdatePanel ID="upInfoPanel" runat="server" UpdateMode="Conditional">
      <ContentTemplate>
        <asp:Literal ID="litInfoPanel" runat="server" />
      </ContentTemplate>
      <Triggers>
        <asp:AsyncPostBackTrigger ControlID="btnLoadConvo" EventName="Click" />
      </Triggers>
    </asp:UpdatePanel>
  </aside>
</div>

<!-- Notification tray is outside transformed/overflow-clipping sidebar containers. -->
<div class="notif-tray d-none" id="notifTray">
  <div class="d-flex align-items-center justify-content-between p-3" style="border-bottom:1px solid var(--line);">
    <strong class="font-display" style="font-size:.9rem;">Notifications</strong>
    <button type="button" id="markAllReadBtn" class="icon-btn" style="width:auto;height:auto;padding:.2rem .6rem;font-size:.75rem;font-family:var(--font-display);font-weight:600;color:var(--signal-500);">Mark all read</button>
  </div>
  <asp:UpdatePanel ID="upNotifs" runat="server" UpdateMode="Conditional">
    <ContentTemplate>
      <div style="max-height:340px;overflow-y:auto;" class="thin-scroll" id="notifList">
        <asp:Repeater ID="rptNotifs" runat="server">
          <ItemTemplate>
            <div class="notif-row <%# (bool)Eval("IsRead") ? "" : "unread" %>"
                 role="button" tabindex="0"
                 data-message-id="<%# Eval("MessageId") %>"
                 data-is-mention="<%# Eval("IsMention").ToString().ToLowerInvariant() %>"
                 data-convo-type="<%# Eval("ConvoType") %>"
                 data-convo-id="<%# Eval("ConvoId") %>">
              <div class="avatar" style="width:34px;height:34px;font-size:.78rem;flex-shrink:0;" data-bg="<%# Eval("SenderColor") %>">
                <%# Eval("SenderInitials") %>
              </div>
              <div style="min-width:0;flex:1;">
                <div class="d-flex justify-content-between">
                  <span style="font-size:.8rem;font-weight:600;"><%# System.Web.HttpUtility.HtmlEncode(Eval("FromName").ToString()) %></span>
                  <span class="font-mono" style="font-size:.66rem;color:var(--ash-400);"><%# Eval("TimeAgo") %></span>
                </div>
                <div class="notif-preview" style="font-size:.78rem;color:var(--ash-500);overflow:hidden;text-overflow:ellipsis;white-space:nowrap;">
                  <%# System.Web.HttpUtility.HtmlEncode(Eval("PreviewText").ToString()) %>
                </div>
              </div>
            </div>
          </ItemTemplate>
        </asp:Repeater>
        <asp:Panel ID="pnlNoNotifications" runat="server" CssClass="notif-empty-state"
            style="padding:1.5rem 1rem;text-align:center;font-size:.82rem;color:var(--ash-500);">
          You're all caught up.
        </asp:Panel>
      </div>
    </ContentTemplate>
    <Triggers>
      <asp:AsyncPostBackTrigger ControlID="btnLoadConvo" EventName="Click" />
      <asp:AsyncPostBackTrigger ControlID="btnMarkAllRead" EventName="Click" />
    </Triggers>
  </asp:UpdatePanel>
</div>

<!-- ── MODALS ──────────────────────────────────────────────────────── -->

<!-- New conversation / channel modal -->
<div class="modal fade" id="newConvoModal" tabindex="-1">
  <div class="modal-dialog modal-dialog-centered">
    <div class="modal-content" style="border-radius:var(--r-lg);border:none;overflow:hidden;">
      <div class="modal-header" style="border-bottom:1px solid var(--line);">
        <h5 class="font-display fw-bold mb-0" style="font-size:1.05rem;">Start something new</h5>
        <button type="button" class="btn-close" data-bs-dismiss="modal"></button>
      </div>
      <ul class="nav nav-pills gap-2 px-3 pt-3" id="newModalTabs">
        <li class="nav-item"><button type="button" class="nav-link active rounded-pill" data-target="tab-dm" style="font-family:var(--font-display);font-size:.8rem;font-weight:600;">Direct message</button></li>
        <li class="nav-item"><button type="button" class="nav-link rounded-pill" data-target="tab-ch" style="font-family:var(--font-display);font-size:.8rem;font-weight:600;">Create channel</button></li>
      </ul>
      <div class="modal-body pt-3">

        <!-- DM search -->
        <div id="tab-dm">
          <asp:UpdatePanel ID="upUserSearch" runat="server" UpdateMode="Conditional">
            <ContentTemplate>
              <asp:TextBox ID="txtUserSearch" runat="server" CssClass="field-input mb-3"
                  placeholder="Search people…" AutoPostBack="true"
                  OnTextChanged="txtUserSearch_TextChanged" />
              <div style="max-height:280px;overflow-y:auto;" class="thin-scroll">
                <asp:Repeater ID="rptUserSearch" runat="server" OnItemCommand="rptUserSearch_ItemCommand">
                  <ItemTemplate>
                    <asp:LinkButton ID="btnSelectUser" runat="server" CssClass="rail-item w-100 mb-1"
                        CommandName="StartDM" CommandArgument='<%# Eval("UserId") %>'
                        style="color:var(--ash-800);" CausesValidation="false">
                      <%# BuildUserSearchItem(Eval("DisplayName").ToString(), Eval("Username").ToString(), ((RelayChat.Web.Models.User)Container.DataItem).GetInitials(), ((RelayChat.Web.Models.User)Container.DataItem).GetAvatarColor(), (bool)Eval("IsOnline")) %>
                    </asp:LinkButton>
                  </ItemTemplate>
                </asp:Repeater>
              </div>
            </ContentTemplate>
          </asp:UpdatePanel>
        </div>

        <!-- Create channel -->
        <div id="tab-ch" class="d-none">
          <label class="field-label" for="<%= txtNewChannelName.ClientID %>">Channel name</label>
          <asp:TextBox ID="txtNewChannelName" runat="server" CssClass="field-input mb-3"
              placeholder="e.g. release-planning" MaxLength="100" />
          <asp:RequiredFieldValidator ID="rfvChannelName" runat="server"
              ControlToValidate="txtNewChannelName"
              ErrorMessage="Enter a channel name."
              Display="Dynamic" CssClass="val-error"
              ValidationGroup="ChannelGroup" />

          <label class="field-label" for="<%= txtNewChannelTopic.ClientID %>">Description</label>
          <asp:TextBox ID="txtNewChannelTopic" runat="server" CssClass="field-input mb-3"
              placeholder="What's this channel for?" MaxLength="300" />

          <asp:Button ID="btnCreateChannel" runat="server" Text="Create channel"
              CssClass="btn-signal w-100" style="padding:.65rem;"
              OnClick="btnCreateChannel_Click" ValidationGroup="ChannelGroup" />
        </div>
      </div>
    </div>
  </div>
</div>

<!-- Settings modal -->
<div class="modal fade" id="settingsModal" tabindex="-1" aria-labelledby="settingsModalTitle" aria-hidden="true">
  <div class="modal-dialog modal-dialog-centered modal-lg settings-dialog">
    <div class="modal-content" style="border-radius:var(--r-lg);border:none;overflow:hidden;">
      <div class="settings-layout">
        <div class="settings-sidebar">
          <h5 id="settingsModalTitle" class="visually-hidden">Settings</h5>
          <p class="px-3 mb-3" style="font-size:.68rem;font-weight:700;text-transform:uppercase;letter-spacing:.08em;color:var(--ash-400);font-family:var(--font-display);">Settings</p>
          <button type="button" class="settings-tab-btn active" data-tab="profile">Profile</button>
          <button type="button" class="settings-tab-btn" data-tab="notifications">Notifications</button>
          <button type="button" class="settings-tab-btn" data-tab="appearance">Appearance</button>
          <button type="button" class="settings-tab-btn" data-tab="privacy">Privacy</button>
        </div>
        <div class="settings-content p-4" style="position:relative;">
          <button type="button" class="btn-close float-end" data-bs-dismiss="modal"></button>

          <!-- Profile panel -->
          <div class="settings-panel active" id="settings-profile">
            <h5 class="font-display fw-bold mb-3">Profile</h5>
            <asp:UpdatePanel ID="upSettings" runat="server" UpdateMode="Conditional">
              <ContentTemplate>
                <div class="mb-3">
                  <label class="field-label" for="<%= txtSetDisplayName.ClientID %>">Display name</label>
                  <asp:TextBox ID="txtSetDisplayName" runat="server" CssClass="field-input" MaxLength="100" />
                  <asp:RequiredFieldValidator ID="rfvSetDisplayName" runat="server"
                      ControlToValidate="txtSetDisplayName"
                      ErrorMessage="Display name is required."
                      Display="Dynamic" CssClass="val-error"
                      ValidationGroup="SettingsGroup" />
                </div>
                <div class="mb-3">
                  <label class="field-label" for="<%= txtSetStatus.ClientID %>">Status message</label>
                  <asp:TextBox ID="txtSetStatus" runat="server" CssClass="field-input" MaxLength="200"
                      placeholder="What are you working on?" />
                </div>
                <asp:Button ID="btnSaveProfile" runat="server" Text="Save changes"
                    CssClass="btn-signal" style="padding:.6rem 1.2rem;"
                    OnClick="btnSaveProfile_Click" ValidationGroup="SettingsGroup" />
                <asp:Panel ID="pnlSettingsSaved" runat="server" Visible="false"
                    style="color:var(--pulse-500);font-size:.82rem;margin-top:.5rem;">
                  ✅ Profile saved.
                </asp:Panel>
              </ContentTemplate>
              <Triggers>
                <asp:AsyncPostBackTrigger ControlID="btnUpdatePresence" EventName="Click" />
              </Triggers>
            </asp:UpdatePanel>
          </div>

          <!-- Notifications panel -->
          <div class="settings-panel" id="settings-notifications">
            <h5 class="font-display fw-bold mb-3">Notifications</h5>
            <div class="d-flex align-items-center justify-content-between p-3 rounded-3 mb-2" style="background:var(--paper-50);border:1px solid var(--line);">
              <div><div style="font-weight:600;font-size:.85rem;">In-app toasts</div><div style="font-size:.78rem;color:var(--ash-500);">Show pop-up toasts for new messages</div></div>
              <button type="button" class="relay-switch on" id="swToasts" data-toggle="toasts"></button>
            </div>
            <div class="d-flex align-items-center justify-content-between p-3 rounded-3 mb-2" style="background:var(--paper-50);border:1px solid var(--line);">
              <div><div style="font-weight:600;font-size:.85rem;">Sound alerts</div><div style="font-size:.78rem;color:var(--ash-500);">Play a sound for new messages</div></div>
              <button type="button" class="relay-switch" id="swSound" data-toggle="sound"></button>
            </div>
            <div class="d-flex align-items-center justify-content-between p-3 rounded-3 mb-2" style="background:var(--paper-50);border:1px solid var(--line);">
              <div><div style="font-weight:600;font-size:.85rem;">Mentions only</div><div style="font-size:.78rem;color:var(--ash-500);">Only notify when you're directly mentioned in a channel</div></div>
              <button type="button" class="relay-switch" id="swMentions" data-toggle="mentions"></button>
            </div>
          </div>

          <!-- Appearance panel -->
          <div class="settings-panel" id="settings-appearance">
            <h5 class="font-display fw-bold mb-3">Appearance</h5>
            <p class="field-label">Font size</p>
            <div class="d-flex gap-2 mb-4">
              <button type="button" class="btn-ghost flex-grow-1" data-size="0.85">Small</button>
              <button type="button" class="btn-signal flex-grow-1" data-size="1">Medium</button>
              <button type="button" class="btn-ghost flex-grow-1" data-size="1.18">Large</button>
            </div>
            <div class="d-flex align-items-center justify-content-between p-3 rounded-3" style="background:var(--paper-50);border:1px solid var(--line);">
              <div><div style="font-weight:600;font-size:.85rem;">Compact mode</div><div style="font-size:.78rem;color:var(--ash-500);">Show more messages by reducing spacing</div></div>
              <button type="button" class="relay-switch" id="compactSwitch" data-toggle="compact"></button>
            </div>
          </div>

          <!-- Privacy panel -->
          <div class="settings-panel" id="settings-privacy">
            <h5 class="font-display fw-bold mb-3">Privacy</h5>
            <div class="d-flex align-items-center justify-content-between p-3 rounded-3 mb-2" style="background:var(--paper-50);border:1px solid var(--line);">
              <div><div style="font-weight:600;font-size:.85rem;">Read receipts</div><div style="font-size:.78rem;color:var(--ash-500);">Let others know when you've read their messages</div></div>
              <button type="button" class="relay-switch on" id="swReadReceipts" data-toggle="receipts"></button>
            </div>
            <div class="d-flex align-items-center justify-content-between p-3 rounded-3 mb-2" style="background:var(--paper-50);border:1px solid var(--line);">
              <div><div style="font-weight:600;font-size:.85rem;">Show online status</div><div style="font-size:.78rem;color:var(--ash-500);">Let others see when you're active</div></div>
              <button type="button" class="relay-switch on" id="swOnlineStatus" data-toggle="onlinestatus"></button>
            </div>
            <div class="d-flex align-items-center justify-content-between p-3 rounded-3 mb-2" style="background:var(--paper-50);border:1px solid var(--line);">
              <div><div style="font-weight:600;font-size:.85rem;">Message previews in notifications</div><div style="font-size:.78rem;color:var(--ash-500);">Include message text in browser notifications</div></div>
              <button type="button" class="relay-switch on" id="swPreviews" data-toggle="previews"></button>
            </div>
          </div>

          <!-- Shared save indicator (shown briefly after any setting is persisted) -->
          <div id="settingsSavedBadge" style="display:none;position:absolute;bottom:1.2rem;right:1.5rem;background:var(--pulse-500);color:#fff;font-size:.75rem;font-family:var(--font-display);font-weight:700;padding:.35rem .8rem;border-radius:var(--r-pill);box-shadow:var(--shadow-sm);">✓ Saved</div>

        </div>
      </div>
    </div>
  </div>
</div>

<!-- Thread offcanvas -->
<div class="offcanvas offcanvas-end" tabindex="-1" id="threadOffcanvas" style="width:340px;">
  <div class="offcanvas-header" style="border-bottom:1px solid var(--line);">
    <div>
      <h6 class="offcanvas-title font-display fw-bold" style="font-size:.95rem;">Thread</h6>
      <div class="font-mono" style="font-size:.7rem;color:var(--ash-400);" id="threadReplyCount"></div>
    </div>
    <button type="button" class="btn-close" data-bs-dismiss="offcanvas"></button>
  </div>
  <div class="offcanvas-body d-flex flex-column p-0">
    <div id="threadParent" style="padding:1rem;border-bottom:1px solid var(--line);background:var(--paper-50);flex-shrink:0;"></div>
    <div id="threadReplies" class="flex-grow-1 thin-scroll" style="overflow-y:auto;padding:.75rem 1rem;"></div>
    <div style="flex-shrink:0;padding:.75rem;">
      <div class="composer">
        <asp:UpdatePanel ID="upThreadComposer" runat="server" UpdateMode="Conditional">
          <ContentTemplate>
            <asp:TextBox ID="txtThreadReply" runat="server" TextMode="MultiLine" Rows="2"
                placeholder="Reply in thread…"
                style="width:100%;border:none;outline:none;resize:none;padding:.7rem .9rem;font-family:inherit;font-size:.88rem;color:var(--ash-800);background:transparent;" />
            <div class="composer-bottom">
              <span></span>
              <asp:Button ID="btnThreadSend" runat="server" Text="Reply"
                  CssClass="btn-signal" style="padding:.4rem .9rem;font-size:.8rem;"
                  OnClick="btnThreadSend_Click" ValidationGroup="ThreadGroup" />
            </div>
          </ContentTemplate>
        </asp:UpdatePanel>
      </div>
    </div>
  </div>
</div>

</form>

<!-- Edit message modal -->
<div class="modal fade" id="editMsgModal" tabindex="-1">
  <div class="modal-dialog modal-dialog-centered">
    <div class="modal-content" style="border-radius:var(--r-lg);border:none;overflow:hidden;">
      <div class="modal-header" style="border-bottom:1px solid var(--line);">
        <h5 class="font-display fw-bold mb-0" style="font-size:1rem;">Edit message</h5>
        <button type="button" class="btn-close" data-bs-dismiss="modal"></button>
      </div>
      <div class="modal-body">
        <textarea id="editMsgTextarea" class="field-input" rows="3"
            style="resize:vertical;min-height:80px;font-family:inherit;font-size:.88rem;"></textarea>
      </div>
      <div class="modal-footer" style="border-top:1px solid var(--line);">
        <button type="button" class="btn-ghost" data-bs-dismiss="modal">Cancel</button>
        <button type="button" class="btn-signal" id="editMsgSaveBtn" style="padding:.5rem 1.1rem;">Save changes</button>
      </div>
    </div>
  </div>
</div>

<script src="https://cdn.jsdelivr.net/npm/bootstrap@5.3.3/dist/js/bootstrap.bundle.min.js"></script>
<script>
/* ── Current user info from hidden fields ──────────────────────────── */
var CU = {
    id:       document.getElementById('<%= hfCurrentUserId.ClientID %>').value,
    name:     document.getElementById('<%= hfCurrentUserName.ClientID %>').value,
    initials: document.getElementById('<%= hfCurrentUserInitials.ClientID %>').value,
    color:    document.getElementById('<%= hfCurrentUserColor.ClientID %>').value,
    role:     document.getElementById('<%= hfCurrentUserRole.ClientID %>').value
};

/* ── State ──────────────────────────────────────────────────────────── */
var activeType = null, activeId = null;
var settingsStorageKey = 'relay-chat-settings-v1';
var defaultSettings = {
    toasts: true, sound: false, mentions: false,
    receipts: true, compact: false, onlinestatus: true, previews: true, fontSize: '1'
};
var userSettings = loadUserSettings();
var toastsEnabled = userSettings.toasts;
var readReceiptsEnabled = userSettings.receipts;
var mutedConvos = {};   // key "type_id" → true
var pinnedConvos = {};  // key "type_id" → true
var activeFilter = 'all';

function loadUserSettings() {
    var serialized;
    try {
        serialized = window.localStorage.getItem(settingsStorageKey);
    } catch (error) {
        console.warn('Unable to read saved Relay settings.', error);
        return Object.assign({}, defaultSettings);
    }
    if (!serialized) return Object.assign({}, defaultSettings);
    try {
        var parsed = Object.assign({}, defaultSettings, JSON.parse(serialized));
        if (['0.85', '1', '1.18'].indexOf(String(parsed.fontSize)) < 0)
            parsed.fontSize = defaultSettings.fontSize;
        Object.keys(defaultSettings).forEach(function(key) {
            if (key !== 'fontSize') parsed[key] = parsed[key] === true;
        });
        return parsed;
    } catch (error) {
        console.warn('Saved Relay settings could not be parsed.', error);
        return Object.assign({}, defaultSettings);
    }
}
function saveUserSettings() {
    try {
        window.localStorage.setItem(settingsStorageKey, JSON.stringify(userSettings));
    } catch (error) {
        console.warn('Unable to save Relay settings.', error);
    }
}
/* ── Persist settings to the server via hidden-field postback ──────── */
function saveSettingsToServer() {
    var form = document.getElementById('form1');
    if (!form) return;
    var fields = {
        hdnSettingToasts:        String(!!userSettings.toasts),
        hdnSettingSound:         String(!!userSettings.sound),
        hdnSettingMentions:      String(!!userSettings.mentions),
        hdnSettingFontSize:      String(userSettings.fontSize || '1'),
        hdnSettingCompact:       String(!!userSettings.compact),
        hdnSettingReadReceipts:  String(!!userSettings.receipts),
        hdnSettingOnlineStatus:  String(!!userSettings.onlinestatus),
        hdnSettingPreviews:      String(!!userSettings.previews)
    };
    Object.keys(fields).forEach(function(name) {
        // Reuse existing hidden input or create a new one
        var hf = form.querySelector('input[name="' + name + '"]');
        if (!hf) {
            hf = document.createElement('input');
            hf.type = 'hidden';
            hf.name = name;
            form.appendChild(hf);
        }
        hf.value = fields[name];
    });
    __doPostBack('<%= btnSaveUserSettings.UniqueID %>', '');
}
function applyUserSettings() {
    document.querySelectorAll('.relay-switch[data-toggle]').forEach(function(sw) {
        sw.classList.toggle('on', !!userSettings[sw.dataset.toggle]);
    });
    toastsEnabled = !!userSettings.toasts;
    readReceiptsEnabled = !!userSettings.receipts;
    document.body.classList.toggle('hide-receipts', !readReceiptsEnabled);
    document.body.classList.toggle('compact-mode', !!userSettings.compact);
    document.body.classList.toggle('mentions-only', !!userSettings.mentions);
    document.documentElement.style.setProperty('--chat-font-scale', userSettings.fontSize);
    document.querySelectorAll('[data-size]').forEach(function(button) {
        var selected = button.dataset.size === userSettings.fontSize;
        button.classList.toggle('btn-signal', selected);
        button.classList.toggle('btn-ghost', !selected);
    });
    filterNotificationRows();
}

/* ── Conversation selection ─────────────────────────────────────────── */
function activateConvoUI(type, id) {
    activeType = type; activeId = id;
    document.getElementById('composerWrap').style.display = 'block';
    renderConvoActions(type, id);
    if (window.innerWidth <= 900) {
        var rail = document.getElementById('rail');
        var convoCol = document.getElementById('convoCol');
        if (rail) rail.classList.add('hide-mobile');
        if (convoCol) convoCol.classList.add('show-mobile');
    }
}
function clearConversationUI() {
    activeType = null;
    activeId = null;
    var title = document.getElementById('convoTitle');
    var subtitle = document.getElementById('convoSubtitle');
    var avatar = document.getElementById('convoAvatarWrap');
    var actions = document.getElementById('convoActions');
    var composer = document.getElementById('composerWrap');
    var infoPanel = document.getElementById('infoPanel');
    var searchBar = document.getElementById('inConvoSearchBar');
    if (title) title.textContent = 'Select a conversation';
    if (subtitle) subtitle.textContent = 'Choose a DM or channel to get started';
    if (avatar) avatar.innerHTML = '';
    if (actions) actions.innerHTML = '';
    if (composer) composer.style.display = 'none';
    if (infoPanel) infoPanel.classList.remove('show');
    if (searchBar) searchBar.classList.add('d-none');
    var searchInput = document.getElementById('inConvoSearchInput');
    if (searchInput) searchInput.value = '';
    var rail = document.getElementById('rail');
    var convoCol = document.getElementById('convoCol');
    if (window.innerWidth <= 900) {
        if (rail) rail.classList.remove('hide-mobile');
        if (convoCol) convoCol.classList.remove('show-mobile');
    }
}
function closeNewConvoModal() {
    var modal = document.getElementById('newConvoModal');
    if (modal) bootstrap.Modal.getOrCreateInstance(modal).hide();
}
if (window.pendingConvoActivation) {
    activateConvoUI(window.pendingConvoActivation.type, window.pendingConvoActivation.id);
    closeNewConvoModal();
    window.pendingConvoActivation = null;
}
function selectConvo(type, id) {
    activateConvoUI(type, id);

    // Keep the selection in the hidden fields. The Button's event argument
    // must remain empty for ASP.NET event validation.
    var hfType = document.getElementById('<%= hfSelectedConvoType.ClientID %>');
    var hfId   = document.getElementById('<%= hfSelectedConvoId.ClientID %>');
    if (hfType) hfType.value = type;
    if (hfId)   hfId.value   = String(id);

    __doPostBack('<%= btnLoadConvo.UniqueID %>', '');
}

/* ── Convo header action bar ─────────────────────────────────────────── */
function renderConvoActions(type, id) {
    var key = type + '_' + id;
    var isMuted = !!mutedConvos[key];
    var isPinned = !!pinnedConvos[key];
    var isChannel = type === 'channel';
    document.getElementById('convoActions').innerHTML =
        '<button type="button" class="icon-btn" id="searchInConvoBtn" title="Search in conversation">' +
          '<svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><circle cx="11" cy="11" r="7"/><path d="m21 21-4.3-4.3"/></svg></button>' +
        '<button type="button" class="icon-btn" id="infoPanelBtn" title="Contact / channel info" aria-controls="infoPanel" aria-expanded="false">' +
          '<svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><circle cx="12" cy="12" r="10"/><line x1="12" y1="16" x2="12" y2="12"/><line x1="12" y1="8" x2="12.01" y2="8"/></svg></button>' +
        '<div class="dropdown">' +
          '<button type="button" class="icon-btn" data-bs-toggle="dropdown" aria-label="More options">' +
            '<svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><circle cx="12" cy="12" r="1"/><circle cx="19" cy="12" r="1"/><circle cx="5" cy="12" r="1"/></svg></button>' +
          '<ul class="dropdown-menu dropdown-menu-end" style="font-size:.85rem;">' +
            '<li><button type="button" class="dropdown-item" id="muteConvoBtn">' + (isMuted ? 'Unmute conversation' : 'Mute conversation') + '</button></li>' +
            '<li><button type="button" class="dropdown-item" id="pinConvoBtn">' + (isPinned ? 'Unpin conversation' : 'Pin conversation') + '</button></li>' +
            '<li><button type="button" class="dropdown-item text-danger" id="leaveConvoBtn">' + (isChannel ? 'Leave channel' : 'Hide conversation') + '</button></li>' +
          '</ul>' +
        '</div>';

    var infoPanel = document.getElementById('infoPanel');
    var infoPanelBtn = document.getElementById('infoPanelBtn');
    var infoPanelOpen = !!(infoPanel && infoPanel.classList.contains('show'));
    infoPanelBtn.classList.toggle('active', infoPanelOpen);
    infoPanelBtn.setAttribute('aria-expanded', infoPanelOpen ? 'true' : 'false');

    document.getElementById('searchInConvoBtn').addEventListener('click', toggleInConvoSearch);
    infoPanelBtn.addEventListener('click', toggleInfoPanel);
    document.getElementById('muteConvoBtn').addEventListener('click', function() {
        mutedConvos[key] = !mutedConvos[key];
        showToast(mutedConvos[key] ? 'Muted' : 'Unmuted',
            mutedConvos[key] ? 'You won\'t receive toasts for this conversation.' : 'Notifications restored.');
        applyMuteFlags();
        renderConvoActions(type, id);
    });
    document.getElementById('pinConvoBtn').addEventListener('click', function() {
        pinnedConvos[key] = !pinnedConvos[key];
        showToast(pinnedConvos[key] ? 'Pinned' : 'Unpinned',
            pinnedConvos[key] ? 'Moved to your pinned conversations.' : 'Removed from pinned.');
        applyPinned();
        renderConvoActions(type, id);
    });
    document.getElementById('leaveConvoBtn').addEventListener('click', function() {
        var prompt = isChannel
            ? 'Leave this channel? You will need an invitation to rejoin.'
            : 'Hide this conversation from your list? You can start it again later.';
        if (confirm(prompt))
            __doPostBack(
                isChannel ? '<%= btnLeaveChannel.UniqueID %>' : '<%= btnHideConversation.UniqueID %>',
                '');
    });
}

/* ── In-conversation search ─────────────────────────────────────────── */
function toggleInConvoSearch() {
    var bar = document.getElementById('inConvoSearchBar');
    bar.classList.toggle('d-none');
    if (!bar.classList.contains('d-none'))
        document.getElementById('inConvoSearchInput').focus();
    else
        document.getElementById('inConvoSearchInput').value = '';
}
document.getElementById('inConvoSearchInput') && document.getElementById('inConvoSearchInput').addEventListener('input', function() {
    var q = this.value.trim().toLowerCase();
    var visible = 0;
    document.querySelectorAll('#msgScroll .msg-row[data-msg-id]').forEach(function(row) {
        var bubble = row.querySelector('.bubble');
        if (!bubble) return;
        var show = (!q || bubble.textContent.toLowerCase().includes(q));
        /** @type {HTMLElement} */ (row).style.display = show ? '' : 'none';
        if (show) visible++;
    });
    var empty = document.getElementById('searchEmptyState');
    if (empty) empty.classList.toggle('d-none', !(q && visible === 0));
});

/* ── Rail view: tab filter + search + empty state ───────────────────── */
function refreshRailView() {
    var q = (document.getElementById('railSearch') ? /** @type {HTMLInputElement} */ (document.getElementById('railSearch')).value : '').trim().toLowerCase();
    var visible = 0;
    document.querySelectorAll('#railList .rail-item').forEach(function(item) {
        var el = /** @type {HTMLElement} */ (item);
        var type = el.dataset.type || '';
        var unread = parseInt(el.dataset.unread || '0', 10);
        var nameEl = item.querySelector('.name');
        var name = nameEl ? nameEl.textContent.toLowerCase() : '';
        var passFilter = (activeFilter === 'all') ||
                         (activeFilter === 'direct'   && type === 'dm') ||
                         (activeFilter === 'channels' && type === 'channel') ||
                         (activeFilter === 'unread'   && unread > 0);
        var passSearch = (q === '' || name.indexOf(q) !== -1);
        var show = passFilter && passSearch;
        el.style.display = show ? '' : 'none';
        if (show) visible++;
    });
    var empty = document.getElementById('railEmptyState');
    if (empty) {
        if (visible === 0) {
            empty.classList.remove('d-none');
            empty.innerHTML = (activeFilter === 'unread')
                ? '<div class="d-flex flex-column align-items-center text-center py-5"><div style="width:40px;height:40px;border-radius:50%;background:rgba(255,255,255,.07);display:flex;align-items:center;justify-content:center;margin-bottom:.75rem;"><svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="#5B5B72" stroke-width="2"><path d="M20 6 9 17l-5-5"/></svg></div><p style="color:var(--ink-text-dimmer);font-size:.85rem;">All caught up!</p></div>'
                : '<div class="d-flex flex-column align-items-center text-center py-5"><p style="color:var(--ink-text-dimmer);font-size:.85rem;">No matches found.</p></div>';
        } else {
            empty.classList.add('d-none');
            empty.innerHTML = '';
        }
    }
}
document.querySelectorAll('.rail-tab').forEach(function(tab) {
    tab.addEventListener('click', function(event) {
        event.preventDefault();
        document.querySelectorAll('.rail-tab').forEach(function(t) { t.classList.remove('active'); });
        tab.classList.add('active');
        activeFilter = /** @type {HTMLElement} */ (tab).dataset.filter || 'all';
        refreshRailView();
    });
});
var railSearchEl = document.getElementById('railSearch');
if (railSearchEl) railSearchEl.addEventListener('input', refreshRailView);

/* ── Rail sections: collapse + hide-when-empty ──────────────────────── */
function toggleRailSection(name) {
    var sec = document.getElementById('railSection' + (name === 'dms' ? 'DMs' : 'Channels'));
    if (sec) sec.classList.toggle('collapsed');
}
function refreshRailSections() {
    ['railSectionDMs', 'railSectionChannels'].forEach(function(id) {
        var sec = document.getElementById(id);
        if (!sec) return;
        sec.style.display = sec.querySelector('.rail-item') ? '' : 'none';
    });
}

/* ── Pinned conversations (client-side) ─────────────────────────────── */
function applyPinned() {
    var list = document.getElementById('pinnedList');
    var section = document.getElementById('railSectionPinned');
    if (!list || !section) return;
    list.innerHTML = '';
    var count = 0;
    Object.keys(pinnedConvos).forEach(function(key) {
        if (!pinnedConvos[key]) return;
        var item = /** @type {HTMLElement|null} */ (document.querySelector('#railList .rail-item[data-id="' + key + '"]'));
        if (item) { list.appendChild(item); count++; }
    });
    section.style.display = count ? '' : 'none';
    applyMuteFlags();
}

/* ── Muted indicator on rail items ──────────────────────────────────── */
function muteIconHtml() {
    return '<span class="mute-flag" title="Muted"><svg width="11" height="11" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><path d="M13.73 21a2 2 0 0 1-3.46 0"/><path d="M18.63 13A17.9 17.9 0 0 1 18 8"/><path d="M6.26 6.26A5.86 5.86 0 0 0 6 8c0 7-3 9-3 9h14"/><path d="M18 8a6 6 0 0 0-9.33-5"/><line x1="1" y1="1" x2="23" y2="23"/></svg></span>';
}
function applyMuteFlags() {
    document.querySelectorAll('#railList .rail-item').forEach(function(item) {
        var el = /** @type {HTMLElement} */ (item);
        var nameEl = item.querySelector('.name');
        if (!nameEl) return;
        var flag = nameEl.querySelector('.mute-flag');
        if (mutedConvos[el.dataset.id || '']) {
            if (!flag) nameEl.insertAdjacentHTML('beforeend', muteIconHtml());
        } else if (flag) {
            flag.remove();
        }
    });
}

/* ── Message loading skeleton ───────────────────────────────────────── */
function showMessageSkeleton() {
    var scroll = document.getElementById('msgScroll');
    if (!scroll) return;
    var rows = [true, false, true, false].map(function(own) {
        var w = 180 + Math.floor(Math.random() * 90);
        return '<div class="skel-row ' + (own ? 'own' : '') + '">' +
            (own ? '' : '<div class="skel-avatar skel-pulse"></div>') +
            '<div class="skel-bubble skel-pulse" style="width:' + w + 'px;"></div></div>';
    }).join('');
    scroll.innerHTML = rows;
}
function showMessageLoadError() {
    var scroll = document.getElementById('msgScroll');
    if (!scroll) return;
    scroll.innerHTML = '<div role="alert" class="empty-state" style="display:flex;flex-direction:column;align-items:center;justify-content:center;min-height:240px;text-align:center;">' +
        '<p style="color:var(--ash-800);font-weight:600;font-size:.95rem;margin-bottom:.25rem;">Unable to load messages.</p>' +
        '<p style="color:var(--ash-500);font-size:.85rem;">Select this conversation again to retry.</p></div>';
}

/* ── Notification tray ──────────────────────────────────────────────── */
var notifBtn = document.getElementById('notifBtn');
function positionNotificationTray() {
    var tray = document.getElementById('notifTray');
    if (!tray || !notifBtn || tray.classList.contains('d-none')) return;
    var buttonRect = notifBtn.getBoundingClientRect();
    var width = tray.getBoundingClientRect().width;
    var left = Math.max(12, Math.min(buttonRect.left, window.innerWidth - width - 12));
    tray.style.left = left + 'px';
    tray.style.right = 'auto';
    tray.style.top = Math.max(12, buttonRect.bottom + 8) + 'px';
    var trayRect = tray.getBoundingClientRect();
    if (trayRect.bottom > window.innerHeight - 12) {
        tray.style.top = Math.max(12, buttonRect.top - trayRect.height - 8) + 'px';
    }
    if (tray.getBoundingClientRect().bottom > window.innerHeight - 12)
        tray.style.top = Math.max(12, window.innerHeight - tray.offsetHeight - 12) + 'px';
}
if (notifBtn) notifBtn.addEventListener('click', function(e) {
    e.stopPropagation();
    var tray = document.getElementById('notifTray');
    if (tray) {
        tray.classList.toggle('d-none');
        positionNotificationTray();
    }
});
window.addEventListener('resize', positionNotificationTray);
document.addEventListener('click', function(e) {
    var tray = document.getElementById('notifTray');
    if (tray && !tray.classList.contains('d-none') &&
        !tray.contains(/** @type {Node} */ (e.target)) &&
        !(/** @type {HTMLElement} */ (e.target).closest('#notifBtn'))) {
        tray.classList.add('d-none');
    }
});
var markAllReadBtn = document.getElementById('markAllReadBtn');
if (markAllReadBtn) markAllReadBtn.addEventListener('click', function(e) {
    e.stopPropagation();
    e.preventDefault();
    __doPostBack('<%= btnMarkAllRead.UniqueID %>', '');
});
// Click a notification row to navigate to that conversation
document.addEventListener('click', function(e) {
    var row = /** @type {HTMLElement} */ (e.target).closest('.notif-row');
    if (!row) return;
    var ctype = /** @type {HTMLElement} */ (row).dataset.convoType;
    var cid = /** @type {HTMLElement} */ (row).dataset.convoId;
    if (ctype && cid && cid !== '0') {
        var tray = document.getElementById('notifTray');
        if (tray) tray.classList.add('d-none');
        selectConvo(ctype, cid);
    }
    row.classList.remove('unread');
});
document.addEventListener('keydown', function(e) {
    if (e.key !== 'Enter' && e.key !== ' ') return;
    var row = /** @type {HTMLElement} */ (e.target).closest('.notif-row');
    if (row) {
        e.preventDefault();
        row.click();
    }
});
var seenNotificationIds = {};
var notificationsInitialized = false;
var notificationAudio = null;
function filterNotificationRows() {
    var rows = Array.prototype.slice.call(document.querySelectorAll('#notifList .notif-row'));
    var visibleRows = 0;
    rows.forEach(function(row) {
        var visible = !userSettings.mentions ||
            row.dataset.convoType !== 'channel' || row.dataset.isMention === 'true';
        row.style.display = visible ? '' : 'none';
        if (visible) visibleRows++;
    });
    var empty = document.querySelector('#notifList .notif-empty-state');
    if (empty) {
        empty.textContent = rows.length && userSettings.mentions && !visibleRows
            ? 'No channel mentions yet.'
            : "You're all caught up.";
        empty.style.display = visibleRows ? 'none' : '';
    }
}
function requestBrowserNotificationPermission() {
    if (!('Notification' in window)) {
        showToast('Browser notifications unavailable', 'This browser does not support desktop notifications.');
        return;
    }
    if (Notification.permission === 'default') {
        Notification.requestPermission().then(function(permission) {
            if (permission !== 'granted')
                showToast('Permission not granted', 'Allow browser notifications in your browser settings to receive them.');
        }).catch(function(error) {
            console.warn('Unable to request browser notification permission.', error);
        });
    } else if (Notification.permission !== 'granted') {
        showToast('Permission not granted', 'Allow browser notifications in your browser settings to receive them.');
    }
}
function ensureAudioContext() {
    var AudioContextConstructor = window.AudioContext || window.webkitAudioContext;
    if (!AudioContextConstructor) {
        showToast('Sound unavailable', 'This browser does not support audio alerts.');
        return;
    }
    if (!notificationAudio) notificationAudio = new AudioContextConstructor();
    if (notificationAudio.state === 'suspended')
        notificationAudio.resume().catch(function(error) {
            console.warn('Unable to resume notification audio.', error);
        });
}
function playNotificationSound() {
    if (!userSettings.sound) return;
    ensureAudioContext();
    if (!notificationAudio || notificationAudio.state !== 'running') return;
    var oscillator = notificationAudio.createOscillator();
    var gain = notificationAudio.createGain();
    oscillator.frequency.value = 880;
    gain.gain.setValueAtTime(.08, notificationAudio.currentTime);
    gain.gain.exponentialRampToValueAtTime(.001, notificationAudio.currentTime + .18);
    oscillator.connect(gain);
    gain.connect(notificationAudio.destination);
    oscillator.start();
    oscillator.stop(notificationAudio.currentTime + .18);
}
function checkForNewNotifications() {
    var rows = Array.prototype.slice.call(document.querySelectorAll('#notifList .notif-row'));
    if (!notificationsInitialized) {
        rows.forEach(function(row) { seenNotificationIds[row.dataset.messageId || ''] = true; });
        notificationsInitialized = true;
        filterNotificationRows();
        return;
    }

    rows.forEach(function(row) {
        var id = row.dataset.messageId || '';
        if (!id || seenNotificationIds[id]) return;
        seenNotificationIds[id] = true;
        var isMention = row.dataset.isMention === 'true';
        if (userSettings.mentions && row.dataset.convoType === 'channel' && !isMention) return;

        var sender = row.querySelector('.d-flex span');
        var preview = row.querySelector('.notif-preview');
        var title = sender ? sender.textContent.trim() : 'New message';
        var body = preview ? preview.textContent.trim() : '';
        if (toastsEnabled) showToast(title, body || 'You have a new message.');
        playNotificationSound();
        if (userSettings.previews && 'Notification' in window && Notification.permission === 'granted') {
            var browserNotification = new Notification(title, {
                body: body || 'You have a new message.',
                tag: 'relay-message-' + id
            });
            browserNotification.onclick = function() {
                window.focus();
                selectConvo(row.dataset.convoType, row.dataset.convoId);
                browserNotification.close();
            };
        }
    });
    filterNotificationRows();
}

/* ── Info panel toggle ──────────────────────────────────────────────── */
function toggleInfoPanel() {
    var panel = document.getElementById('infoPanel');
    if (!panel) return;
    var isOpen = panel.classList.toggle('show');
    var btn = document.getElementById('infoPanelBtn');
    if (btn) {
        btn.classList.toggle('active', isOpen);
        btn.setAttribute('aria-expanded', isOpen ? 'true' : 'false');
    }
}

/* ── Back button (mobile) ───────────────────────────────────────────── */
var backBtn = document.getElementById('backBtn');
if (backBtn) backBtn.addEventListener('click', function() {
    var rail = document.getElementById('rail');
    var convoCol = document.getElementById('convoCol');
    if (rail) rail.classList.remove('hide-mobile');
    if (convoCol) convoCol.classList.remove('show-mobile');
});

/* ── Settings tabs ──────────────────────────────────────────────────── */
document.querySelectorAll('.settings-tab-btn').forEach(function(btn) {
    btn.addEventListener('click', function() {
        document.querySelectorAll('.settings-tab-btn').forEach(function(b) { b.classList.remove('active'); });
        btn.classList.add('active');
        document.querySelectorAll('.settings-panel').forEach(function(p) { p.classList.remove('active'); p.style.display = 'none'; });
        var panel = document.getElementById('settings-' + btn.dataset.tab);
        if (panel) { panel.classList.add('active'); panel.style.display = 'block'; }
    });
});

/* ── Settings toggles ───────────────────────────────────────────────── */
document.querySelectorAll('.relay-switch[data-toggle]').forEach(function(sw) {
    sw.addEventListener('click', function() {
        var key = sw.dataset.toggle;
        userSettings[key] = !userSettings[key];
        saveUserSettings();
        applyUserSettings();
        saveSettingsToServer();

        if (key === 'sound' && userSettings.sound) {
            ensureAudioContext();
        }
        if (key === 'previews' && userSettings.previews) {
            requestBrowserNotificationPermission();
        }
    });
});

/* ── New conversation modal tabs ────────────────────────────────────── */
document.querySelectorAll('#newModalTabs .nav-link').forEach(function(btn) {
    btn.addEventListener('click', function() {
        document.querySelectorAll('#newModalTabs .nav-link').forEach(function(b) { b.classList.remove('active'); });
        btn.classList.add('active');
        document.getElementById('tab-dm').classList.toggle('d-none', btn.dataset.target !== 'tab-dm');
        document.getElementById('tab-ch').classList.toggle('d-none', btn.dataset.target !== 'tab-ch');
    });
});

/* ── Appearance: font size ──────────────────────────────────────────── */
document.querySelectorAll('[data-size]').forEach(function(btn) {
    btn.addEventListener('click', function() {
        userSettings.fontSize = btn.dataset.size;
        saveUserSettings();
        applyUserSettings();
        saveSettingsToServer();
    });
});

/* ── Scroll messages to bottom after UpdatePanel refresh ────────────── */
function scrollToBottom() {
    var el = document.getElementById('msgScroll');
    if (el) el.scrollTop = el.scrollHeight;
}
function afterAjaxRefresh() {
    scrollToBottom();
    applyDataBgColors();
    initComposerUI();
    wireHoverBars();
    refreshRailSections();
    applyPinned();
    applyMuteFlags();
    refreshRailView();
    updateEmptyState();
    applyUserSettings();
    checkForNewNotifications();
    positionNotificationTray();
}

/* ── Empty conversation state ───────────────────────────────────────── */
function updateEmptyState() {
    var empty = document.getElementById('noMessagesState');
    var composer = document.getElementById('composerWrap');
    if (!empty) return;
    var hasConvo = composer && composer.style.display !== 'none';
    var count = document.querySelectorAll('#msgScroll .msg-row[data-msg-id]').length;
    empty.style.display = (hasConvo && count === 0) ? 'flex' : 'none';
}
// NOTE: Sys.endRequest is registered once at the bottom of the script
// to include both afterAjaxRefresh and wireTypingIndicator.

/* ── Toast helper ───────────────────────────────────────────────────── */
function showToast(title, body, color) {
    if (!toastsEnabled) return;
    var t = document.createElement('div');
    t.className = 'relay-toast';
    t.innerHTML =
        '<div style="width:32px;height:32px;border-radius:9px;background:' + (color||'var(--signal-500)') +
        ';display:flex;align-items:center;justify-content:center;flex-shrink:0;">' +
        '<svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="white" stroke-width="2.3">' +
        '<path d="M18 8a6 6 0 1 0-12 0c0 7-3 9-3 9h18s-3-2-3-9"/>' +
        '<path d="M13.73 21a2 2 0 0 1-3.46 0"/></svg></div>' +
        '<div style="min-width:0;">' +
        '<div style="font-family:var(--font-display);font-weight:700;font-size:.82rem;">' + escHtml(title) + '</div>' +
        '<div style="font-size:.78rem;color:#B9B9D6;overflow:hidden;text-overflow:ellipsis;white-space:nowrap;">' + escHtml(body) + '</div></div>';
    document.body.appendChild(t);
    setTimeout(function() {
        t.style.opacity = '0'; t.style.transform = 'translateX(20px)'; t.style.transition = '.25s';
        setTimeout(function() { t.remove(); }, 260);
    }, 3800);
}
function escHtml(s) {
    var d = document.createElement('div'); d.textContent = s; return d.innerHTML;
}

/* ── Mobile: show convo column when a conversation is selected ───────── */
document.addEventListener('click', function(e) {
    var item = /** @type {HTMLElement} */ (e.target).closest('.rail-item');
    if (item && window.innerWidth <= 900) {
        var rail = document.getElementById('rail');
        var convoCol = document.getElementById('convoCol');
        if (rail) rail.classList.add('hide-mobile');
        if (convoCol) convoCol.classList.add('show-mobile');
    }
});

/* ── Emoji picker ───────────────────────────────────────────────────── */
var EMOJI_GROUPS = {
    'Smileys':  ['😀','😂','😍','🤔','😊','😅','🥲','😭','🥳','😎','🤩','😬'],
    'Gestures': ['👍','👎','🙌','👏','🤝','💪','🫡','✌️','🤙','👋','🫶','🙏'],
    'Objects':  ['🔥','💯','✅','❌','⭐','💡','🚀','🎉','💬','📎','🔗','📊']
};
var activeEmojiCat = 'Smileys';
function renderEmojiPicker() {
    var cats = Object.keys(EMOJI_GROUPS);
    document.getElementById('emojiCatTabs').innerHTML = cats.map(function(c) {
        return '<button class="' + (c === activeEmojiCat ? 'active' : '') + '" data-cat="' + c + '">' + c + '</button>';
    }).join('');
    document.querySelectorAll('#emojiCatTabs button').forEach(function(b) {
        b.addEventListener('click', function() { activeEmojiCat = b.dataset.cat; renderEmojiPicker(); });
    });
    document.getElementById('emojiGrid').innerHTML = EMOJI_GROUPS[activeEmojiCat].map(function(e) {
        return '<button type="button">' + e + '</button>';
    }).join('');
    document.querySelectorAll('#emojiGrid button').forEach(function(b) {
        b.addEventListener('click', function() {
            var ta = document.querySelector('#upComposer textarea, #<%= txtMessage.ClientID %>');
            if (!ta) ta = document.getElementById('<%= txtMessage.ClientID %>');
            if (ta) { ta.value += b.textContent; ta.dispatchEvent(new Event('input')); ta.focus(); }
            document.getElementById('emojiPop').classList.add('d-none');
        });
    });
}
renderEmojiPicker();
document.addEventListener('click', function(e) {
    var pop = document.getElementById('emojiPop');
    if (pop && !pop.classList.contains('d-none') &&
        !pop.contains(e.target) && e.target.id !== 'emojiBtn') {
        pop.classList.add('d-none');
    }
});

/* ── Attach button → triggers hidden file input ─────────────────────── */
var attachBtn = document.getElementById('attachBtn');
if (attachBtn) attachBtn.addEventListener('click', function() {
    var fi = document.getElementById('fileInput');
    if (fi) fi.click();
});

/* ── File upload via XHR ────────────────────────────────────────────── */
function uploadFile(input) {
    if (!input.files || !input.files[0]) return;
    var file = input.files[0];
    var maxBytes = 10 * 1024 * 1024;
    if (file.size > maxBytes) {
        showToast('File too large', 'The maximum attachment size is 10 MB.', 'var(--danger)');
        input.value = '';
        return;
    }

    if (!activeType || !activeId) {
        showToast('No conversation', 'Open a conversation before attaching a file.', 'var(--warn)');
        input.value = '';
        return;
    }

    var fd = new FormData();
    fd.append('file', file);
    if (activeType === 'dm')      fd.append('conversationId', activeId);
    if (activeType === 'channel') fd.append('channelId',      activeId);

    var progress = document.getElementById('uploadProgress');
    var bar      = document.getElementById('uploadProgressBar');
    if (progress) progress.style.display = 'block';
    if (bar)      bar.style.width = '5%';

    var xhr = new XMLHttpRequest();
    xhr.open('POST', '<%= ResolveUrl("~/FileUploadHandler.ashx") %>', true);

    xhr.upload.onprogress = function(e) {
        if (e.lengthComputable && bar)
            bar.style.width = Math.round(e.loaded / e.total * 90) + '%';
    };

    xhr.onload = function() {
        if (bar) bar.style.width = '100%';
        setTimeout(function() {
            if (progress) progress.style.display = 'none';
            if (bar)      bar.style.width = '0';
        }, 400);

        try {
            var resp = JSON.parse(xhr.responseText);
            if (resp.ok) {
                showToast('File uploaded', escHtml(resp.fileName || 'File') + ' was sent.', 'var(--pulse-500)');
                // Trigger a conversation reload so the new attachment message appears
                selectConvo(activeType, activeId);
            } else {
                showToast('Upload failed', resp.error || 'Could not upload the file.', 'var(--danger)');
            }
        } catch(err) {
            showToast('Upload failed', 'Unexpected server response.', 'var(--danger)');
        }
        input.value = '';
    };

    xhr.onerror = function() {
        if (progress) progress.style.display = 'none';
        showToast('Upload failed', 'Network error — check your connection.', 'var(--danger)');
        input.value = '';
    };

    xhr.send(fd);
}

/* ── Message hover bars (wire after each UpdatePanel refresh) ──────── */
function wireHoverBars() {
    // React button on hover bar / reaction-add button
    document.querySelectorAll('.msg-hover-react').forEach(function(btn) {
        var el = /** @type {HTMLElement} */ (btn);
        if (el.dataset.wired === '1') return; el.dataset.wired = '1';
        el.addEventListener('click', function(e) {
            e.stopPropagation();
            var row = /** @type {HTMLElement} */ (el.closest('[data-msg-id]'));
            if (!row) return;
            openMiniEmojiPicker(row.dataset.msgId || '', el);
        });
    });
    // Reply in thread
    document.querySelectorAll('.msg-hover-reply').forEach(function(btn) {
        var el = /** @type {HTMLElement} */ (btn);
        if (el.dataset.wired === '1') return; el.dataset.wired = '1';
        el.addEventListener('click', function(e) {
            e.stopPropagation();
            var row = /** @type {HTMLElement} */ (el.closest('[data-msg-id]'));
            if (row) openThread(row.dataset.msgId || '');
        });
    });
    // More (copy / delete)
    document.querySelectorAll('.msg-hover-more').forEach(function(btn) {
        var el = /** @type {HTMLElement} */ (btn);
        if (el.dataset.wired === '1') return; el.dataset.wired = '1';
        el.addEventListener('click', function(e) {
            e.stopPropagation();
            openMessageMoreMenu(el);
        });
    });
    // Edit button
    document.querySelectorAll('.msg-hover-edit').forEach(function(btn) {
        var el = /** @type {HTMLElement} */ (btn);
        if (el.dataset.wired === '1') return; el.dataset.wired = '1';
        el.addEventListener('click', function(e) {
            e.stopPropagation();
            var row = /** @type {HTMLElement} */ (el.closest('[data-msg-id]'));
            if (!row) return;
            openEditModal(row.dataset.msgId || '', row);
        });
    });
    // Pin button
    document.querySelectorAll('.msg-hover-pin').forEach(function(btn) {
        var el = /** @type {HTMLElement} */ (btn);
        if (el.dataset.wired === '1') return; el.dataset.wired = '1';
        el.addEventListener('click', function(e) {
            e.stopPropagation();
            var row = /** @type {HTMLElement} */ (el.closest('[data-msg-id]'));
            if (!row) return;
            pinMessage(row.dataset.msgId || '');
        });
    });
    // Flag (report) button
    document.querySelectorAll('.msg-hover-flag').forEach(function(btn) {
        var el = /** @type {HTMLElement} */ (btn);
        if (el.dataset.wired === '1') return; el.dataset.wired = '1';
        el.addEventListener('click', function(e) {
            e.stopPropagation();
            var row = /** @type {HTMLElement} */ (el.closest('[data-msg-id]'));
            if (!row) return;
            if (confirm('Report this message for moderation review?')) {
                flagMessage(row.dataset.msgId || '');
            }
        });
    });
}

/* ── Edit message ───────────────────────────────────────────────────── */
var _editMsgId = null;
function openEditModal(msgId, rowEl) {
    _editMsgId = msgId;
    var bubble = rowEl ? rowEl.querySelector('.bubble') : null;
    var ta = document.getElementById('editMsgTextarea');
    if (ta) ta.value = bubble ? bubble.childNodes[0].textContent.trim() : '';
    var modal = bootstrap.Modal.getOrCreateInstance(document.getElementById('editMsgModal'));
    modal.show();
    if (ta) setTimeout(function() { ta.focus(); ta.select(); }, 300);
}
var editSaveBtn = document.getElementById('editMsgSaveBtn');
if (editSaveBtn) editSaveBtn.addEventListener('click', function() {
    if (!_editMsgId) return;
    var ta = document.getElementById('editMsgTextarea');
    var newBody = ta ? ta.value.trim() : '';
    if (!newBody) return;
    var form = document.getElementById('form1');
    appendHidden(form, 'hdnEditMsgId',   _editMsgId);
    appendHidden(form, 'hdnEditMsgBody', newBody);
    bootstrap.Modal.getOrCreateInstance(document.getElementById('editMsgModal')).hide();
    __doPostBack('<%= btnEditMsg.UniqueID %>', '');
    _editMsgId = null;
});

/* ── Pin message ────────────────────────────────────────────────────── */
function pinMessage(msgId) {
    appendHidden(document.getElementById('form1'), 'hdnPinMsgId', msgId);
    __doPostBack('<%= btnPinMsg.UniqueID %>', '');
}
function unpinMessage(pinnedId, msgId) {
    appendHidden(document.getElementById('form1'), 'hdnPinMsgId', msgId);
    __doPostBack('<%= btnPinMsg.UniqueID %>', '');
}

/* ── Flag / report message ──────────────────────────────────────────── */
function flagMessage(msgId) {
    appendHidden(document.getElementById('form1'), 'hdnFlagMsgId', msgId);
    __doPostBack('<%= btnFlagMsg.UniqueID %>', '');
}

/* ── Block / unblock user ───────────────────────────────────────────── */
function blockUser(userId) {
    appendHidden(document.getElementById('form1'), 'hdnBlockUserId', userId);
    __doPostBack('<%= btnBlockUser.UniqueID %>', '');
}

/* ── Invite user to channel ─────────────────────────────────────────── */
function inviteToChannel(userId) {
    appendHidden(document.getElementById('form1'), 'hdnInviteUserId', userId);
    __doPostBack('<%= btnInviteToChannel.UniqueID %>', '');
}

/* ── Remove channel member ──────────────────────────────────────────── */
function removeChannelMember(userId) {
    if (!confirm('Remove this member from the channel?')) return;
    appendHidden(document.getElementById('form1'), 'hdnRemoveMemberUserId', userId);
    __doPostBack('<%= btnRemoveChannelMember.UniqueID %>', '');
}
function transferChannelOwnership(userId) {
    if (!confirm('Transfer channel ownership to this member? You will remain a member but lose owner controls.')) return;
    appendHidden(document.getElementById('form1'), 'hdnTransferOwnerUserId', userId);
    __doPostBack('<%= btnTransferChannelOwner.UniqueID %>', '');
}

/* ── Utility: append a temporary hidden input to the form ───────────── */
function appendHidden(form, name, value) {
    var hf = document.createElement('input');
    hf.type = 'hidden'; hf.name = name; hf.value = value;
    form.appendChild(hf);
}

/* ── Presence heartbeat ─────────────────────────────────────────────── */
// Refreshes this authenticated session's presence while the page is active.
var _presenceUrl = '<%= ResolveUrl("~/PresenceHandler.ashx") %>';

function sendPresence(action) {
    var fd = new FormData();
    fd.append('action', action);
    var xhr = new XMLHttpRequest();
    xhr.open('POST', _presenceUrl, true);
    if (action === 'heartbeat') {
        xhr.onload = function() {
            var active = false;
            try {
                active = xhr.status >= 200 && xhr.status < 300 && JSON.parse(xhr.responseText).ok === true;
            } catch (error) {
                console.warn('Presence heartbeat returned an invalid response.', error);
            }
            updateOwnPresenceUI(active);
        };
        xhr.onerror = function() {
            updateOwnPresenceUI(false);
        };
    }
    xhr.send(fd);
}

// Initial heartbeat on load
sendPresence('heartbeat');

// Repeat every 25 seconds
setInterval(function() {
    if (!document.hidden) sendPresence('heartbeat');
}, 25000);

// A hidden tab is still part of the authenticated session; only refresh when visible.
document.addEventListener('visibilitychange', function() {
    if (!document.hidden) sendPresence('heartbeat');
});

/* ── Typing indicator ───────────────────────────────────────────────── */
// Detects keystrokes in the composer, sends a typing signal to the server,
// then sends a "stop typing" signal after 3 s of inactivity.
var _typingTimeout  = null;
var _isTyping       = false;
var _pollUrl        = '<%= ResolveUrl("~/PresenceHandler.ashx") %>';

function sendTypingSignal(typing) {
    if (!activeType || !activeId) return;
    var fd = new FormData();
    fd.append('action',    'typing');
    fd.append('convoType', activeType);
    fd.append('convoId',   String(activeId));
    fd.append('typing',    typing ? 'true' : 'false');
    var xhr = new XMLHttpRequest();
    xhr.open('POST', _presenceUrl, true);
    xhr.send(fd);
    _isTyping = typing;
}

// Hook into the composer textarea — wired after UpdatePanel refresh too
function wireTypingIndicator() {
    var ta = document.getElementById('<%= txtMessage.ClientID %>');
    if (!ta || ta.dataset.typingWired === '1') return;
    ta.dataset.typingWired = '1';

    ta.addEventListener('input', function() {
        if (!_isTyping) sendTypingSignal(true);
        clearTimeout(_typingTimeout);
        _typingTimeout = setTimeout(function() { sendTypingSignal(false); }, 3000);
    });

    ta.addEventListener('keydown', function(e) {
        // On Enter-to-send, immediately clear the typing signal
        if (e.key === 'Enter' && !e.shiftKey) {
            clearTimeout(_typingTimeout);
            sendTypingSignal(false);
        }
    });
}
wireTypingIndicator();

/* ── Poll for typing signals from others ────────────────────────────── */
// Polls every 2 s when a conversation is active.
// Updates the subtitle area and shows/hides the typing bubble.
setInterval(function() {
    if (!activeType || !activeId) return;
    var url = _pollUrl + '?action=poll&convoType=' + encodeURIComponent(activeType) +
              '&convoId=' + encodeURIComponent(activeId);
    var xhr = new XMLHttpRequest();
    xhr.open('GET', url, true);
    xhr.onload = function() {
        try {
            var data = JSON.parse(xhr.responseText);
            if (!data.ok) return;
            updateTypingUI(data.typing || []);
        } catch(e) {}
    };
    xhr.send();
}, 2000);

function updateTypingUI(names) {
    var row     = document.getElementById('typingRow');
    var sub     = document.getElementById('convoSubtitle');
    var subText = sub ? sub.dataset.baseSubtitle || sub.textContent : '';

    if (names.length === 0) {
        if (row) row.style.display = 'none';
        // Restore subtitle only if it was replaced by a typing message
        if (sub && sub.dataset.wasTyping === '1') {
            sub.textContent = sub.dataset.baseSubtitle || '';
            sub.dataset.wasTyping = '0';
        }
    } else {
        if (row) {
            row.style.display = 'flex';
            var scroll = document.getElementById('msgScroll');
            if (scroll) scroll.scrollTop = scroll.scrollHeight;
        }
        if (sub) {
            if (!sub.dataset.baseSubtitle || sub.dataset.wasTyping !== '1')
                sub.dataset.baseSubtitle = sub.textContent;
            var label = names.length === 1
                ? escHtml(names[0]) + ' is typing…'
                : names.length + ' people are typing…';
            sub.textContent = label;
            sub.dataset.wasTyping = '1';
        }
    }
}

// Re-wire typing indicator after every UpdatePanel refresh
if (typeof Sys !== 'undefined') {
    var _pgr = Sys.WebForms.PageRequestManager.getInstance();

    // Track whether the in-flight postback is a conversation load.
    // Only show the skeleton for btnLoadConvo — other async postbacks
    // (timer tick, settings save, reactions, etc.) must not leave the
    // skeleton sitting in place if upMessages was not refreshed.
    var _loadingConvo = false;

    _pgr.add_beginRequest(function(sender, args) {
        var trigger = args.get_postBackElement();
        // trigger is null for Timer postbacks; for __doPostBack calls it's the
        // element whose name == __EVENTTARGET, which for btnLoadConvo is 'btnLoadConvo'.
        var loadConvoName = '<%= btnLoadConvo.UniqueID %>';
        _loadingConvo = !!(trigger && (trigger.name === loadConvoName || trigger.id === loadConvoName));
        if (_loadingConvo) showMessageSkeleton();
    });

    _pgr.add_endRequest(function(sender, args) {
        var loadFailed = _loadingConvo && args.get_error();
        _loadingConvo = false;
        if (loadFailed) {
            showMessageLoadError();
            args.set_errorHandled(true);
        }
        wireTypingIndicator();
        afterAjaxRefresh();
    });
}

/* ── Message "more" mini menu ───────────────────────────────────────── */
function openMessageMoreMenu(anchorBtn) {
    document.querySelectorAll('.mini-menu').forEach(function(m) { m.remove(); });
    var row = /** @type {HTMLElement} */ (anchorBtn.closest('[data-msg-id]'));
    if (!row) return;
    var msgId = row.dataset.msgId || '';
    var isOwn = anchorBtn.dataset.own === 'true';

    var menu = document.createElement('div');
    menu.className = 'mini-menu';
    menu.innerHTML =
        '<button type="button" data-act="copy">Copy text</button>' +
        (isOwn ? '<button type="button" data-act="delete" class="danger">Delete message</button>' : '');

    anchorBtn.parentNode.style.position = 'relative';
    anchorBtn.parentNode.appendChild(menu);

    menu.querySelector('[data-act="copy"]').addEventListener('click', function(e) {
        e.stopPropagation();
        var bubble = row.querySelector('.bubble');
        if (bubble && navigator.clipboard) navigator.clipboard.writeText(bubble.textContent.trim()).catch(function() {});
        showToast('Copied', 'Message text copied to clipboard.');
        menu.remove();
    });
    var del = menu.querySelector('[data-act="delete"]');
    if (del) del.addEventListener('click', function(e) {
        e.stopPropagation();
        menu.remove();
        if (confirm('Delete this message? This cannot be undone.')) deleteMessage(msgId);
    });

    setTimeout(function() {
        document.addEventListener('click', function h(e) {
            if (!menu.contains(e.target)) { menu.remove(); document.removeEventListener('click', h); }
        });
    }, 0);
}

/* ── Delete message via hidden postback ─────────────────────────────── */
function deleteMessage(msgId) {
    appendHidden(document.getElementById('form1'), 'hdnDeleteMsgId', msgId);
    __doPostBack('<%= btnDeleteMsg.UniqueID %>', '');
}

/* ── Composer: formatting, auto-grow, Enter-to-send, voice ──────────── */
function applyFormat(type) {
    var ta = document.getElementById('<%= txtMessage.ClientID %>');
    if (!ta) return;
    var wrap = { bold: ['**', '**'], italic: ['*', '*'], code: ['`', '`'], link: ['[', '](https://)'] }[type];
    if (!wrap) return;
    var start = ta.selectionStart, end = ta.selectionEnd;
    var sel = ta.value.slice(start, end) || 'text';
    ta.value = ta.value.slice(0, start) + wrap[0] + sel + wrap[1] + ta.value.slice(end);
    ta.focus();
    var send = document.getElementById('<%= btnSend.ClientID %>');
    if (send) send.disabled = !ta.value.trim();
}
function initComposerUI() {
    var ta = document.getElementById('<%= txtMessage.ClientID %>');
    var send = document.getElementById('<%= btnSend.ClientID %>');
    if (ta && ta.dataset.composerWired !== '1') {
        ta.dataset.composerWired = '1';
        var sync = function() {
            ta.style.height = 'auto';
            ta.style.height = Math.min(ta.scrollHeight, 120) + 'px';
            if (send) send.disabled = !ta.value.trim();
        };
        ta.addEventListener('input', sync);
        ta.addEventListener('keydown', function(e) {
            if (e.key === 'Enter' && !e.shiftKey) {
                e.preventDefault();
                if (ta.value.trim()) { if (send) send.disabled = false; if (send) send.click(); }
            }
        });
        sync();
    }
    var eBtn = document.getElementById('emojiBtn');
    if (eBtn && eBtn.dataset.composerWired !== '1') {
        eBtn.dataset.composerWired = '1';
        eBtn.addEventListener('click', function(e) {
            e.stopPropagation();
            var pop = document.getElementById('emojiPop');
            pop.classList.toggle('d-none');
            if (!pop.classList.contains('d-none')) renderEmojiPicker();
        });
    }
    var vBtn = document.getElementById('voiceBtn');
    if (vBtn && vBtn.dataset.composerWired !== '1') {
        vBtn.dataset.composerWired = '1';
        vBtn.addEventListener('click', function() {
            showToast('Voice message', 'Recording requires microphone access (planned enhancement).');
        });
    }
    // Format buttons live outside the UpdatePanel — wire once.
    document.querySelectorAll('[data-fmt]').forEach(function(b) {
        if (b.dataset.composerWired === '1') return; b.dataset.composerWired = '1';
        b.addEventListener('click', function() { applyFormat(b.dataset.fmt); });
    });
}

/* ── Own presence UI (rail footer) ──────────────────────────────────── */
function updateOwnPresenceUI(visible) {
    var dot = document.querySelector('.rail-foot .presence');
    var label = document.querySelector('.rail-foot .status-text');
    if (dot) dot.className = 'presence ' + (visible ? 'online' : 'offline');
    if (label) label.textContent = visible ? '● Active' : '● Appears offline';
}

/* ── Connection banner demo ─────────────────────────────────────────── */
function simulateConnectionBlip() {
    var banner = document.getElementById('connBanner');
    if (!banner) return;
    banner.classList.remove('success');
    banner.innerHTML = '<svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.5"><path d="M23 4v6h-6M1 20v-6h6"/><path d="M3.51 9a9 9 0 0 1 14.85-3.36L23 10M1 14l4.64 4.36A9 9 0 0 0 20.49 15"/></svg> Connection lost — attempting to reconnect…';
    banner.classList.add('show');
    setTimeout(function() {
        banner.classList.add('success');
        banner.innerHTML = '<svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.5"><path d="M20 6 9 17l-5-5"/></svg> Reconnected';
        setTimeout(function() { banner.classList.remove('show'); }, 1400);
    }, 2400);
}

/* ── Mini emoji picker (for reactions on hover) ─────────────────────── */
var QUICK_EMOJIS = ['👍','❤️','😂','🎉','👀','🙌'];
function openMiniEmojiPicker(msgId, anchorBtn) {
    document.querySelectorAll('.mini-emoji-pop').forEach(function(p) { p.remove(); });
    var pop = document.createElement('div');
    pop.className = 'mini-emoji-pop';
    pop.innerHTML = QUICK_EMOJIS.map(function(e) {
        return '<button type="button" data-emoji="' + e + '">' + e + '</button>';
    }).join('');
    anchorBtn.parentNode.style.position = 'relative';
    anchorBtn.parentNode.appendChild(pop);
    pop.querySelectorAll('button').forEach(function(b) {
        b.addEventListener('click', function(e) {
            e.stopPropagation();
            postReaction(msgId, b.dataset.emoji);
            pop.remove();
        });
    });
    setTimeout(function() {
        document.addEventListener('click', function h(e) {
            if (!pop.contains(e.target)) { pop.remove(); document.removeEventListener('click', h); }
        });
    }, 0);
}

/* ── Post reaction via hidden postback ─────────────────────────────── */
function postReaction(msgId, emoji) {
    var form = document.getElementById('form1');
    var hfMsg = document.createElement('input');
    hfMsg.type = 'hidden'; hfMsg.name = 'hdnReactMsgId'; hfMsg.value = msgId;
    var hfEmoji = document.createElement('input');
    hfEmoji.type = 'hidden'; hfEmoji.name = 'hdnReactEmoji'; hfEmoji.value = emoji;
    form.appendChild(hfMsg); form.appendChild(hfEmoji);
    __doPostBack('<%= btnReact.UniqueID %>', msgId + '_' + emoji);
}

/* ── Thread panel ───────────────────────────────────────────────────── */
function openThread(msgId) {
    var form = document.getElementById('form1');
    var hf = document.createElement('input');
    hf.type = 'hidden'; hf.name = 'hdnThreadMsgId'; hf.value = msgId;
    form.appendChild(hf);
    __doPostBack('<%= btnLoadThread.UniqueID %>', msgId);
    var oc = new bootstrap.Offcanvas(document.getElementById('threadOffcanvas'));
    oc.show();
}

/* ── Apply data-bg colours (server-side data-binding avoids invalid CSS) ── */
function applyDataBgColors() {
    document.querySelectorAll('[data-bg]').forEach(function(el) {
        var bg = /** @type {HTMLElement} */ (el).dataset.bg;
        if (bg) /** @type {HTMLElement} */ (el).style.background = bg;
    });
}

scrollToBottom();
applyDataBgColors();
initComposerUI();
wireHoverBars();
refreshRailSections();
applyPinned();
applyMuteFlags();
refreshRailView();
// Seed JS settings from server-persisted values on first load
(function() {
    var hf = document.getElementById('<%= hfUserSettings.ClientID %>');
    if (!hf || !hf.value) return;
    try {
        var serverSettings = JSON.parse(hf.value);
        // Map every server key to the corresponding userSettings key
        var mapping = {
            toasts:          serverSettings.toasts,
            sound:           serverSettings.sound,
            mentions:        serverSettings.mentions,
            receipts:        serverSettings.receipts,
            compact:         serverSettings.compact,
            onlinestatus:    serverSettings.onlinestatus,
            previews:        serverSettings.previews,
            fontSize:        serverSettings.fontSize
        };
        Object.keys(mapping).forEach(function(k) {
            var v = mapping[k];
            if (k === 'fontSize') {
                if (v === '0.85' || v === '1' || v === '1.18') userSettings[k] = v;
            } else if (typeof v === 'boolean') {
                userSettings[k] = v;
            }
        });
        saveUserSettings();
    } catch(e) {}
})();
setTimeout(simulateConnectionBlip, 7000);
updateEmptyState();
applyUserSettings();
checkForNewNotifications();
</script>
</body>
</html>
