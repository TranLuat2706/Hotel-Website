using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using HotelBookingSystem.Data;
using HotelBookingSystem.Models;

namespace HotelBookingSystem.Controllers.API
{
    [Route("api/receptionists")]
    [ApiController]
    public class ReceptionistsController : ControllerBase
    {
        private readonly HotelDbContext _context;

        public ReceptionistsController(HotelDbContext context)
        {
            _context = context;
        }

        // GET: api/Receptionist
        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var receptionists = await _context.Receptionists
        .Select(r => new {
            receptionistId = r.ReceptionistId,
            fullName = r.FullName,
            phone = r.Phone,
            email = r.Email,
            shift = r.Shift
            // KHÔNG lấy UsernameNavigation, Bookings, Payments → tránh lỗi
        })
        .ToListAsync();

            return Ok(receptionists);
        }

        // GET: api/Receptionist/5
        [HttpGet("{id}")]
        public async Task<ActionResult<Receptionist>> GetById(int id)
        {
            var receptionist = await _context.Receptionists.FindAsync(id);

            if (receptionist == null)
            {
                return NotFound();
            }

            return receptionist;
        }

        // PUT: api/Receptionist/5
        // To protect from overposting attacks, see https://go.microsoft.com/fwlink/?linkid=2123754
        [HttpPut("{id}")]
        public async Task<IActionResult> Update(int id, [FromBody] Receptionist receptionist)
        {
            if (id != receptionist.ReceptionistId)
            {
                return BadRequest("ID mismatch");
            }

            var rec = await _context.Receptionists.FindAsync(id);
            if (rec == null) return NotFound();

            rec.FullName = receptionist.FullName;
            rec.Phone = receptionist.Phone;
            rec.Email = receptionist.Email;
            rec.Shift = receptionist.Shift;

            await _context.SaveChangesAsync();
            return NoContent();
        }

        // POST: api/Receptionist
        // To protect from overposting attacks, see https://go.microsoft.com/fwlink/?linkid=2123754
        [HttpPost]
        public async Task<ActionResult<Receptionist>> Create([FromBody] Receptionist receptionist)
        {
            if (string.IsNullOrEmpty(receptionist.Username))
                return BadRequest("Username is required");

            // Check account tồn tại
            var account = await _context.Accounts
                .FirstOrDefaultAsync(a => a.Username == receptionist.Username);

            if (account == null)
                return BadRequest("Account does not exist");

            _context.Receptionists.Add(receptionist);
            await _context.SaveChangesAsync();

            return CreatedAtAction(nameof(GetById),
                new { id = receptionist.ReceptionistId },
                receptionist);
        }


        // DELETE: api/Receptionist/5
        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            var receptionist = await _context.Receptionists.FindAsync(id);
            if (receptionist == null)
            {
                return NotFound();
            }

            _context.Receptionists.Remove(receptionist);
            await _context.SaveChangesAsync();

            return NoContent();
        }
    }
}
