using Nycthemeron.API.Models;
using Nycthemeron.API.Data;
using Nycthemeron.API;
using System.Security.Cryptography;
using System.Text;

public static class DbInitializer
{
    public static void Initialize(GameDbContext context)
    {
        if (!context.Database.CanConnect())
        {
            context.Database.EnsureCreated();
        }

        if (context.Database.EnsureCreated())
        {
            // database was just created → seed basic data below
        }

        var getTalents = new GetTalents();
        var talents = getTalents.GetMany();

        var races = new GetRace().Races();

        var melee = new GetWeapons().Melee();
        var ranged = new GetWeapons().Ranged();
        var magic = new GetWeapons().Magic();

        var globalWeapons =
        melee
        .Concat(ranged)
        .Concat(magic)
        .ToList();

        // Create a test user if none exists
        if (!context.Users.Any())
        {
            CreatePasswordHash("password", out byte[] passwordHash, out byte[] passwordSalt);

            var testUser = new User
            {
                UserName = "user",
                PasswordHash = passwordHash,
                PasswordSalt = passwordSalt,
                Admin = false
            };
            context.Users.Add(testUser);
            context.SaveChanges(); // <- ensures testUser.Id is set

            // 2️⃣ Create a default party without a GameMaster
            var defaultParty = new Party
            {
                Name = "Test Party",
                GameMasterUserId = null
            };
            context.Parties.Add(defaultParty);
            context.SaveChanges(); // <- ensures defaultParty.Id is set

            // 3️⃣ Add the test user as a member of the party
            var partyMember = new PartyMember
            {
                UserId = testUser.Id,
                PartyId = defaultParty.Id,
                IsGameMaster = false
            };
            context.PartyMembers.Add(partyMember);
            context.SaveChanges();
        }


        context.Talents.AddRange(talents);
        context.Items.AddRange(globalWeapons);
        context.Races.AddRange(races);
        context.SaveChanges();
    }
    
        private static void CreatePasswordHash(string password, out byte[] passwordHash, out byte[] passwordSalt)
    {
        using var hmac = new HMACSHA512();
        passwordSalt = hmac.Key; // unique salt
        passwordHash = hmac.ComputeHash(Encoding.UTF8.GetBytes(password));
    }
}