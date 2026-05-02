using Microsoft.EntityFrameworkCore;
using ChatApi.Models;

namespace ChatApi.Data
{
    public class ApplicationDbContext(
        DbContextOptions<ApplicationDbContext> options
        ) : DbContext(options)
    {
        public DbSet<User> Users { get; set; }
        public DbSet<Chat> Chats { get; set; }
        public DbSet<ChatParticipant> ChatParticipants { get; set; }
        public DbSet<Message> Messages { get; set; }
        public DbSet<GroupChat> GroupChats { get; set; }
        public DbSet<GroupChatMember> GroupChatMembers { get; set; }
        public DbSet<GroupMessage> GroupMessages { get; set; }
        public DbSet<MessageReaction> MessageReactions { get; set; }
        public DbSet<UserBlock> UserBlocks { get; set; }


        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // User configuration


            modelBuilder.Entity<User>()
                .HasIndex(u => u.Email)
                .IsUnique();

            modelBuilder.Entity<User>()
                .HasIndex(u => u.Username)
                .IsUnique();

            modelBuilder.Entity<MessageReaction>()
                .HasIndex(r => new { r.MessageId, r.UserId })
                .IsUnique();

            modelBuilder.Entity<UserBlock>()
                .HasIndex(b => new { b.UserId, b.BlockedUserId })
                .IsUnique();
            // Chat configuration
            modelBuilder.Entity<Chat>()
                .HasMany(c => c.Participants)
                .WithOne(p => p.Chat)
                .OnDelete(DeleteBehavior.Cascade);

            // ChatParticipant composite unique constraint
            modelBuilder.Entity<ChatParticipant>()
                .HasIndex(p => new { p.ChatId, p.UserId })
                .IsUnique();

            // Message configuration
            modelBuilder.Entity<Message>()
                .HasOne(m => m.ReplyToMessage)
                .WithMany()
                .HasForeignKey(m => m.ReplyToMessageId)
                .OnDelete(DeleteBehavior.Restrict);

            // GroupChat configuration
            modelBuilder.Entity<GroupChat>()
                .HasIndex(g => g.InviteCode)
                .IsUnique()
                .HasFilter("\"InviteCode\" IS NOT NULL");

            // GroupChatMember composite unique constraint
            modelBuilder.Entity<GroupChatMember>()
                .HasIndex(m => new { m.GroupChatId, m.UserId })
                .IsUnique();

            // GroupMessage configuration
            modelBuilder.Entity<GroupMessage>()
                .HasOne(m => m.ReplyToMessage)
                .WithMany()
                .HasForeignKey(m => m.ReplyToMessageId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}