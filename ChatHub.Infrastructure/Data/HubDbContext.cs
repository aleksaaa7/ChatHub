using ChatHub.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;

namespace ChatHub.Infrastructure.Data
{
    public class HubDbContext : DbContext
    {
        public HubDbContext(DbContextOptions<HubDbContext> options)
      : base(options)
        {
        }

        public DbSet<Contact> Contacts => Set<Contact>();
        public DbSet<Conversation> Conversations => Set<Conversation>();
        public DbSet<ChannelConnection> ChannelConnections => Set<ChannelConnection>();
        public DbSet<Message> Messages => Set<Message>();
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Contact>()
                .HasIndex(c => new { c.ChannelType, c.ExternalId })
                .IsUnique();

            modelBuilder.Entity<Conversation>()
                .HasIndex(c => c.ContactId)
                .IsUnique();
            modelBuilder.Entity<ChannelConnection>()
    .HasIndex(c => c.ChannelType)
    .IsUnique();
        }
    }
}
