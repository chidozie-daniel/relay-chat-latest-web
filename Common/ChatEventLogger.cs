/*
 * DELEGATE IMPLEMENTATION EXAMPLE
 * 
 * This file demonstrates the delegates implemented in ChatService.cs.
 * It shows how other parts of the system could subscribe to chat events
 * using the delegate pattern.
 * 
 * The delegates are:
 * 1. MessageSentHandler      - Custom delegate for message events
 * 2. ChannelCreatedHandler   - Custom delegate for channel creation
 * 3. UserSearchDelegate      - Custom delegate for search operations
 * 
 * Events (multicast delegates):
 * - OnDirectMessageSent      - Fires when a DM is sent
 * - OnChannelMessageSent     - Fires when a channel message is sent
 * - OnChannelCreated         - Fires when a new channel is created
 */

using System;
using System.Collections; // Non-generic collections
using RelayChat.Web.Models;
using RelayChat.Web.Services;

namespace RelayChat.Web.Common
{
    /// <summary>
    /// Example class showing how to subscribe to ChatService events using delegates.
    /// This demonstrates the delegate pattern without breaking existing functionality.
    /// Uses ArrayList (non-generic collection) to maintain event history.
    /// </summary>
    public class ChatEventLogger
    {
        private readonly ChatService _chatService;
        
        // Non-generic collection - stores event log entries as objects
        private readonly ArrayList _eventHistory;
        
        // Generic collection - stores recent message IDs for quick lookup
        private readonly System.Collections.Generic.HashSet<int> _recentMessageIds;

        public ChatEventLogger(ChatService chatService)
        {
            _chatService = chatService ?? throw new ArgumentNullException(nameof(chatService));
            
            // Initialize non-generic collection
            _eventHistory = new ArrayList();
            
            // Initialize generic collection for comparison
            _recentMessageIds = new System.Collections.Generic.HashSet<int>();

            // Subscribe to events using multicast delegates
            _chatService.OnDirectMessageSent += LogDirectMessage;
            _chatService.OnChannelMessageSent += LogChannelMessage;
            _chatService.OnChannelCreated += LogChannelCreation;
        }

        /// <summary>
        /// Handler for direct messages - matches MessageSentHandler delegate signature.
        /// </summary>
        private void LogDirectMessage(Message message, User sender)
        {
            string logEntry = $"[DM] {sender?.DisplayName ?? "Unknown"} sent message ID {message.MessageId} at {message.SentAt}";
            
            // Add to non-generic collection (stores as object)
            _eventHistory.Add(logEntry);
            
            // Add to generic collection for quick lookup
            _recentMessageIds.Add(message.MessageId);
            
            System.Diagnostics.Debug.WriteLine(logEntry);
        }

        /// <summary>
        /// Handler for channel messages - matches MessageSentHandler delegate signature.
        /// </summary>
        private void LogChannelMessage(Message message, User sender)
        {
            string logEntry = $"[Channel] {sender?.DisplayName ?? "Unknown"} sent message ID {message.MessageId} in channel {message.ChannelId} at {message.SentAt}";
            
            // Add to non-generic collection (stores as object)
            _eventHistory.Add(logEntry);
            
            // Add to generic collection for quick lookup
            _recentMessageIds.Add(message.MessageId);
            
            System.Diagnostics.Debug.WriteLine(logEntry);
        }

        /// <summary>
        /// Handler for channel creation - matches ChannelCreatedHandler delegate signature.
        /// </summary>
        private void LogChannelCreation(Channel channel, User creator)
        {
            string logEntry = $"[Channel Created] {channel.Name} (ID: {channel.ChannelId}) by {creator?.DisplayName ?? "Unknown"} at {channel.CreatedAt}";
            
            // Add to non-generic collection (stores as object)
            _eventHistory.Add(logEntry);
            
            System.Diagnostics.Debug.WriteLine(logEntry);
        }
        
        /// <summary>
        /// Returns all logged events as an array (demonstrates ArrayList usage).
        /// </summary>
        public string[] GetEventHistory()
        {
            // Convert non-generic ArrayList to array - requires explicit casting
            return (string[])_eventHistory.ToArray(typeof(string));
        }
        
        /// <summary>
        /// Returns the count of logged events (demonstrates ArrayList property).
        /// </summary>
        public int GetEventCount()
        {
            return _eventHistory.Count;
        }
        
        /// <summary>
        /// Checks if a specific message was logged (demonstrates HashSet generic collection).
        /// </summary>
        public bool WasMessageLogged(int messageId)
        {
            return _recentMessageIds.Contains(messageId);
        }
        
        /// <summary>
        /// Clears the event history (demonstrates ArrayList method).
        /// </summary>
        public void ClearHistory()
        {
            _eventHistory.Clear();
            _recentMessageIds.Clear();
        }

        /// <summary>
        /// Unsubscribe from all events to prevent memory leaks.
        /// </summary>
        public void Unsubscribe()
        {
            _chatService.OnDirectMessageSent -= LogDirectMessage;
            _chatService.OnChannelMessageSent -= LogChannelMessage;
            _chatService.OnChannelCreated -= LogChannelCreation;
        }

        // ── Example of using UserSearchDelegate ─────────────────────────────

        /// <summary>
        /// Demonstrates using a delegate as a function pointer for custom search logic.
        /// </summary>
        public static void DemonstrateSearchDelegate(ChatService chatService)
        {
            // Store the search method as a delegate variable
            ChatService.UserSearchDelegate searchFunc = chatService.SearchUsers;

            // Invoke the delegate just like a method
            var results = searchFunc("john");
            System.Diagnostics.Debug.WriteLine($"Found {results.Count} users matching 'john'");
        }
    }
}
