using EcoBite.Data;
using EcoBite.Hubs;
using EcoBite.Models;
using EcoBite.Models.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using System.Security.Claims;

namespace EcoBite.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize] // You must be logged in to chat
    public class MessagesController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly IHubContext<DonationHub> _hubContext;

        public MessagesController(ApplicationDbContext context, IHubContext<DonationHub> hubContext)
        {
            _context = context;
            _hubContext = hubContext;
        }

        // Sends a message to another user
        [HttpPost("send")]
        public IActionResult SendMessage(SendMessageDto dto)
        {
            var senderId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "0");

            // 1. Validate Receiver Exists
            var receiverExists = _context.Users.Any(u => u.Id == dto.ReceiverId);

            if (!receiverExists)
            {
                return NotFound("Receiver not found.");
            }

            if (senderId == dto.ReceiverId)
            {
                return BadRequest("You cannot send messages to yourself.");
            }

            // 2. Create and Save Message
            var message = new Message
            {
                SenderId = senderId,
                Sender = null!, // EF Handles
                ReceiverId = dto.ReceiverId,
                Receiver = null!, // EF Handles
                Content = dto.Content,
                SentAt = DateTime.UtcNow,
                IsRead = false
            };

            _context.Messages.Add(message);
            _context.SaveChanges();

            // 3. REAL-TIME PUSH (SignalR)
            // We notify the Receiver specifically.
            // Note: SignalR User IDs are string representations of the ClaimTypes.NameIdentifier

            _hubContext.Clients.User(dto.ReceiverId.ToString())
                    .SendAsync("ReceiveMessage", new
                    {
                        SenderId = senderId,
                        Content = dto.Content,
                        SentAt = message.SentAt
                    }).Wait();

            return Ok(new { message = "Message sent successfully!" });

        }

        // Loads the conversation history between "Me" and "Other User"
        [HttpGet("history/{otherUserId}")]

        public IActionResult GetConversation(int otherUserId)
        {
            var myId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "0");

            var messages = _context.Messages
                .Where(m => (m.SenderId == myId && m.ReceiverId == otherUserId) ||
                            (m.SenderId == otherUserId && m.ReceiverId == myId))
                .OrderBy(m => m.SentAt)
                .Select(m => new MessageResponseDto
                {
                    Id = m.Id,
                    SenderId = Convert.ToInt32(m.SenderId),
                    ReceiverId = Convert.ToInt32(m.ReceiverId),
                    Content = m.Content,
                    SentAt = m.SentAt,
                    IsRead = m.IsRead
                })
                .ToList();

            return Ok(messages);

        }

        // Get list of people I have chatted with
        [HttpGet("contacts")]
        public IActionResult GetRecentContacts()
        {
            var myId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "0");

            // Finds unique user IDs from sent/received messages

            var contactIds = _context.Messages
                .Where(m => m.SenderId == myId || m.ReceiverId == myId)
                .Select(m => m.SenderId == myId ? m.ReceiverId : m.SenderId)
                .Distinct()
                .ToList();

            var contacts = _context.Users
                .Where(u => contactIds.Contains(u.Id))
                .Select(u => new
                {
                    u.Id,
                    u.UserName,
                    u.Role
                })
                .ToList();

            return Ok(contacts);
        }

    }
}
