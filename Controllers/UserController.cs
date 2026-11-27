using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Nycthemeron.API.Data;
using Nycthemeron.API.Models;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;

namespace Nycthemeron.API.Controllers
{
    [ApiController]
    [Route("[controller]")]
    public class UsersController : ControllerBase
    {
        private readonly GameDbContext _context;
        private readonly IConfiguration _config;

        public UsersController(GameDbContext context, IConfiguration config)
        {
            _context = context;
            _config = config;
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<UserDto>>> GetUsers()
        {
            var users = await _context.Users
                .Include(u => u.Characters)
                .OrderBy(u => u.Id)
                .ToListAsync();

            return Ok(users.Select(MapUserToDto));
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<UserDto>> GetUser(int id)
        {
            var user = await _context.Users
                .Include(u => u.Characters)
                .FirstOrDefaultAsync(u => u.Id == id);

            if (user == null)
                return NotFound();

            return Ok(MapUserToDto(user));
        }

        [HttpPost]
        public async Task<ActionResult<UserDto>> CreateUser([FromBody] UserRegisterDto dto)
        {
            if (string.IsNullOrWhiteSpace(dto.UserName))
                return BadRequest("Username is required.");

            if (string.IsNullOrWhiteSpace(dto.Password))
                return BadRequest("Password is required.");

            if (await _context.Users.AnyAsync(u => u.UserName == dto.UserName))
                return BadRequest("Username already exists.");

            return await CreateUserInternal(dto);
        }

        [HttpPost("register")]
        public async Task<ActionResult<UserDto>> Register([FromBody] UserRegisterDto dto)
        {
            return await CreateUser(dto);
        }

        [HttpPost("login")]
        public async Task<ActionResult<LoginResponseDto>> Login([FromBody] UserLoginDto dto)
        {
            var user = await _context.Users
                .Include(u => u.Characters)
                .FirstOrDefaultAsync(u => u.UserName == dto.UserName);

            if (user == null)
                return Unauthorized("User not found.");

            if (!VerifyPasswordHash(dto.Password, user.PasswordHash, user.PasswordSalt))
                return Unauthorized("Incorrect password.");

            string token = CreateToken(user);

            return Ok(new LoginResponseDto
            {
                Token = token,
                User = MapUserToDto(user)
            });
        }

        private async Task<ActionResult<UserDto>> CreateUserInternal(UserRegisterDto dto)
        {
            CreatePasswordHash(dto.Password, out byte[] passwordHash, out byte[] passwordSalt);

            var user = new User
            {
                UserName = dto.UserName,
                PasswordHash = passwordHash,
                PasswordSalt = passwordSalt,
                Admin = dto.Admin
            };

            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            return Ok(MapUserToDto(user));
        }

        private static UserDto MapUserToDto(User user)
        {
            return new UserDto
            {
                Id = user.Id,
                UserName = user.UserName,
                Admin = user.Admin,
                Characters = user.Characters.Select(c => new CharacterSheetDto
                {
                    Id = c.Id,
                    Name = c.Name,
                    Age = c.Age,
                    Race = c.Race,
                    Sex = c.Sex,
                    MaxHitpoints = c.MaxHitpoints,
                    CurrentHitpoints = c.CurrentHitpoints,
                    TempHitpoints = c.TempHitpoints,
                    BaseArmor = c.BaseArmor,
                    CurrentArmor = c.CurrentArmor,
                    MagicalArmor = c.MagicalArmor,
                    BaseSpirit = c.BaseSpirit,
                    CurrentSpirit = c.CurrentSpirit,
                    Initiative = c.Initiative,
                    Movement = c.Movement,
                    TalentPoints = c.TalentPoints,
                    PartyId = c.PartyMember?.PartyId,
                    Agility = new CharacterAttributeDto
                    {
                        Title = c.Agility.Title,
                        Value = c.Agility.Value,
                        Aspiration = c.Agility.Aspiration
                    },
                    Body = new CharacterAttributeDto
                    {
                        Title = c.Body.Title,
                        Value = c.Body.Value,
                        Aspiration = c.Body.Aspiration
                    },
                    Mind = new CharacterAttributeDto
                    {
                        Title = c.Mind.Title,
                        Value = c.Mind.Value,
                        Aspiration = c.Mind.Aspiration
                    },
                    Mystic = new CharacterAttributeDto
                    {
                        Title = c.Mystic.Title,
                        Value = c.Mystic.Value,
                        Aspiration = c.Mystic.Aspiration
                    },
                    Presence = new CharacterAttributeDto
                    {
                        Title = c.Presence.Title,
                        Value = c.Presence.Value,
                        Aspiration = c.Presence.Aspiration
                    }
                }).ToList()
            };
        }

        private void CreatePasswordHash(string password, out byte[] hash, out byte[] salt)
        {
            using var hmac = new HMACSHA512();
            salt = hmac.Key;
            hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(password));
        }

        private bool VerifyPasswordHash(string password, byte[] storedHash, byte[] storedSalt)
        {
            using var hmac = new HMACSHA512(storedSalt);
            var computedHash = hmac.ComputeHash(Encoding.UTF8.GetBytes(password));
            return computedHash.SequenceEqual(storedHash);
        }

        private string CreateToken(User user)
        {
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Name, user.UserName),
                new Claim(ClaimTypes.Role, user.Admin ? "Admin" : "User")
            };

            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_config["Jwt:Key"]!));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha512Signature);

            var token = new JwtSecurityToken(
                issuer: _config["Jwt:Issuer"],
                audience: _config["Jwt:Audience"],
                claims: claims,
                expires: DateTime.Now.AddMinutes(Convert.ToDouble(_config["Jwt:ExpireMinutes"])),
                signingCredentials: creds
            );

            return new JwtSecurityTokenHandler().WriteToken(token);
        }
    }
}