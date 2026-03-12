using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;
using HotelBookingSystem.Data;
using HotelBookingSystem.Models;

namespace HotelBookingSystem.Controllers
{
    [Authorize(Roles = "Admin")]
    public class RoomTypeController : Controller
    {
        private readonly HotelDbContext _context;

        public RoomTypeController(HotelDbContext context)
        {
            _context = context;
        }

        // GET: RoomType/SeedSampleData
        //[HttpGet]
        //public async Task<IActionResult> SeedSampleData()
        //{
        //    // Kiểm tra xem đã có dữ liệu chưa
        //    if (await _context.RoomTypes.AnyAsync())
        //    {
        //        TempData["Info"] = "Dữ liệu mẫu đã tồn tại!";
        //        return RedirectToAction(nameof(Index));
        //    }

        //    var sampleRoomTypes = new[]
        //    {
        //        new RoomType
        //        {
        //            RoomTypeName = "Standard Room",
        //            Description = "Phòng tiêu chuẩn với đầy đủ tiện nghi cơ bản",
        //            Amenities = "TV, WiFi miễn phí, Máy lạnh, Tủ lạnh mini",
        //            ImageUrl = "https://images.unsplash.com/photo-1566073771259-6a8506099945?ixlib=rb-4.0.3&ixid=M3wxMjA3fDB8MHxwaG90by1wYWdlfHx8fGVufDB8fHx8fA%3D%3D&auto=format&fit=crop&w=1470&q=80"
        //        },
        //        new RoomType
        //        {
        //            RoomTypeName = "Deluxe Room",
        //            Description = "Phòng cao cấp với không gian rộng rãi và view đẹp",
        //            Amenities = "TV 55 inch, WiFi tốc độ cao, Máy lạnh, Minibar, Ban công",
        //            ImageUrl = "https://images.unsplash.com/photo-1590490360182-c33d57733427?ixlib=rb-4.0.3&ixid=M3wxMjA3fDB8MHxwaG90by1wYWdlfHx8fGVufDB8fHx8fA%3D%3D&auto=format&fit=crop&w=1474&q=80"
        //        },
        //        new RoomType
        //        {
        //            RoomTypeName = "Suite",
        //            Description = "Phòng suite sang trọng với phòng khách riêng biệt",
        //            Amenities = "Smart TV, WiFi cao cấp, Máy lạnh trung tâm, Minibar, Ban công, Bồn tắm jacuzzi",
        //            ImageUrl = "https://images.unsplash.com/photo-1582719478250-c89cae4dc85b?ixlib=rb-4.0.3&ixid=M3wxMjA3fDB8MHxwaG90by1wYWdlfHx8fGVufDB8fHx8fA%3D%3D&auto=format&fit=crop&w=1470&q=80"
        //        }
        //    };

        //    _context.RoomTypes.AddRange(sampleRoomTypes);
        //    await _context.SaveChangesAsync();

        //    TempData["Success"] = "Đã tạo dữ liệu mẫu thành công!";
        //    return RedirectToAction(nameof(Index));
        //}

        // GET: RoomType
        public async Task<IActionResult> Index()
        {
            return View(await _context.RoomTypes.AsNoTracking().ToListAsync());
        }

        // GET: RoomType/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();

            var roomType = await _context.RoomTypes
                .AsNoTracking()
                .FirstOrDefaultAsync(m => m.RoomTypeId == id);

            if (roomType == null) return NotFound();

            return View(roomType);
        }

        // GET: RoomType/Create
        public IActionResult Create() => View();

        // POST: RoomType/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("RoomTypeId,RoomTypeName,Description,Amenities,ImageUrl")] RoomType roomType, IFormFile? imageFile)
        {
            try
            {
                // Process file upload if any
                if (imageFile != null && imageFile.Length > 0)
                {
                    // Check file extension
                    var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".gif", ".webp" };
                    var fileExtension = Path.GetExtension(imageFile.FileName).ToLowerInvariant();
                    
                    if (!allowedExtensions.Contains(fileExtension))
                    {
                        ModelState.AddModelError("ImageFile", "Only image files are accepted: .jpg, .jpeg, .png, .gif, .webp");
                        return View(roomType);
                    }

                    // Check file size (max 5MB)
                    if (imageFile.Length > 5 * 1024 * 1024)
                    {
                        ModelState.AddModelError("ImageFile", "File must not exceed 5MB");
                        return View(roomType);
                    }

                    // Create unique file name
                    var fileName = $"{Guid.NewGuid()}{fileExtension}";
                    var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "images", "roomtypes");
                    
                    // Create directory if it doesn't exist
                    if (!Directory.Exists(uploadsFolder))
                        Directory.CreateDirectory(uploadsFolder);

                    var filePath = Path.Combine(uploadsFolder, fileName);

                    // Save file
                    using (var fileStream = new FileStream(filePath, FileMode.Create))
                    {
                        await imageFile.CopyToAsync(fileStream);
                    }

                    // Set ImageUrl to relative path
                    roomType.ImageUrl = $"/images/roomtypes/{fileName}";
                }

                // Debug: Log received data
                System.Diagnostics.Debug.WriteLine($"Received RoomType: Name={roomType.RoomTypeName}, ImageUrl={roomType.ImageUrl}");

                // Normalize name for case-insensitive & whitespace comparison
                var name = (roomType.RoomTypeName ?? string.Empty).Trim();

                if (string.IsNullOrWhiteSpace(name))
                    ModelState.AddModelError(nameof(RoomType.RoomTypeName), "Room type name is required.");

                // Check image URL if provided (only when not uploading file)
                if (imageFile == null && !string.IsNullOrWhiteSpace(roomType.ImageUrl))
                {
                    if (!Uri.TryCreate(roomType.ImageUrl, UriKind.Absolute, out Uri? uriResult) 
                        || (uriResult.Scheme != Uri.UriSchemeHttp && uriResult.Scheme != Uri.UriSchemeHttps))
                    {
                        // Check if it's a relative path
                        if (!roomType.ImageUrl.StartsWith("/"))
                        {
                            ModelState.AddModelError(nameof(RoomType.ImageUrl), "Image URL must be a valid HTTP/HTTPS URL or start with /");
                        }
                    }
                }

                bool duplicated = await _context.RoomTypes
                    .AnyAsync(rt => rt.RoomTypeName!.ToLower() == name.ToLower());

                if (duplicated)
                    ModelState.AddModelError(nameof(RoomType.RoomTypeName), "Room type name already exists.");

                if (!ModelState.IsValid) 
                {
                    // Debug: Log lỗi validation
                    foreach (var error in ModelState)
                    {
                        System.Diagnostics.Debug.WriteLine($"Validation Error - {error.Key}: {string.Join(", ", error.Value.Errors.Select(e => e.ErrorMessage))}");
                    }
                    return View(roomType);
                }

                roomType.RoomTypeName = name;
                _context.Add(roomType);
                await _context.SaveChangesAsync();
                
                TempData["Success"] = "Room type created successfully!";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                // Debug: Log exception
                System.Diagnostics.Debug.WriteLine($"Error creating RoomType: {ex.Message}");
                ModelState.AddModelError("", "An error occurred while creating the room type. Please try again.");
                return View(roomType);
            }
        }

        // GET: RoomType/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            var roomType = await _context.RoomTypes.FindAsync(id);
            if (roomType == null) return NotFound();

            return View(roomType);
        }

        // POST: RoomType/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("RoomTypeId,RoomTypeName,Description,Amenities,ImageUrl")] RoomType roomType, IFormFile? imageFile)
        {
            if (id != roomType.RoomTypeId) return NotFound();

            try
            {
                // Get current RoomType from database to keep old ImageUrl
                var existingRoomType = await _context.RoomTypes.AsNoTracking().FirstOrDefaultAsync(rt => rt.RoomTypeId == id);
                if (existingRoomType == null) return NotFound();

                // Process file upload if any
                if (imageFile != null && imageFile.Length > 0)
                {
                    // Check file extension
                    var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".gif", ".webp" };
                    var fileExtension = Path.GetExtension(imageFile.FileName).ToLowerInvariant();
                    
                    if (!allowedExtensions.Contains(fileExtension))
                    {
                        ModelState.AddModelError("ImageFile", "Only image files are accepted: .jpg, .jpeg, .png, .gif, .webp");
                        return View(roomType);
                    }

                    // Check file size (max 5MB)
                    if (imageFile.Length > 5 * 1024 * 1024)
                    {
                        ModelState.AddModelError("ImageFile", "File must not exceed 5MB");
                        return View(roomType);
                    }

                    // Delete old file if exists (only delete local files, not external URLs)
                    if (!string.IsNullOrEmpty(existingRoomType.ImageUrl) && existingRoomType.ImageUrl.StartsWith("/images/roomtypes/"))
                    {
                        var oldFilePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", existingRoomType.ImageUrl.TrimStart('/'));
                        if (System.IO.File.Exists(oldFilePath))
                        {
                            System.IO.File.Delete(oldFilePath);
                        }
                    }

                    // Create unique file name
                    var fileName = $"{Guid.NewGuid()}{fileExtension}";
                    var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "images", "roomtypes");
                    
                    // Create directory if it doesn't exist
                    if (!Directory.Exists(uploadsFolder))
                        Directory.CreateDirectory(uploadsFolder);

                    var filePath = Path.Combine(uploadsFolder, fileName);

                    // Lưu file
                    using (var fileStream = new FileStream(filePath, FileMode.Create))
                    {
                        await imageFile.CopyToAsync(fileStream);
                    }

                    // Set ImageUrl to relative path
                    roomType.ImageUrl = $"/images/roomtypes/{fileName}";
                }
                else if (string.IsNullOrWhiteSpace(roomType.ImageUrl))
                {
                    // Nếu không upload file mới và không nhập URL mới, giữ nguyên URL cũ
                    roomType.ImageUrl = existingRoomType.ImageUrl;
                }

                // Debug: Log dữ liệu nhận được
                System.Diagnostics.Debug.WriteLine($"Editing RoomType: Name={roomType.RoomTypeName}, ImageUrl={roomType.ImageUrl}");

                var name = (roomType.RoomTypeName ?? string.Empty).Trim();

                if (string.IsNullOrWhiteSpace(name))
                    ModelState.AddModelError(nameof(RoomType.RoomTypeName), "Room type name is required.");

                // Kiểm tra URL hình ảnh nếu có (chỉ khi không upload file)
                if (imageFile == null && !string.IsNullOrWhiteSpace(roomType.ImageUrl) && roomType.ImageUrl != existingRoomType.ImageUrl)
                {
                    if (!Uri.TryCreate(roomType.ImageUrl, UriKind.Absolute, out Uri? uriResult) 
                        || (uriResult.Scheme != Uri.UriSchemeHttp && uriResult.Scheme != Uri.UriSchemeHttps))
                    {
                        // Kiểm tra xem có phải relative path không
                        if (!roomType.ImageUrl.StartsWith("/"))
                        {
                            ModelState.AddModelError(nameof(RoomType.ImageUrl), "Image URL must be a valid HTTP/HTTPS URL or start with /");
                        }
                    }
                }

                bool duplicated = await _context.RoomTypes
                    .AnyAsync(rt => rt.RoomTypeId != id && rt.RoomTypeName!.ToLower() == name.ToLower());

                if (duplicated)
                    ModelState.AddModelError(nameof(RoomType.RoomTypeName), "Room type name already exists.");

                if (!ModelState.IsValid) 
                {
                    // Debug: Log lỗi validation
                    foreach (var error in ModelState)
                    {
                        System.Diagnostics.Debug.WriteLine($"Validation Error - {error.Key}: {string.Join(", ", error.Value.Errors.Select(e => e.ErrorMessage))}");
                    }
                    return View(roomType);
                }

                roomType.RoomTypeName = name;
                _context.Update(roomType);
                await _context.SaveChangesAsync();
                
                TempData["Success"] = "Room type updated successfully!";
                return RedirectToAction(nameof(Index));
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!RoomTypeExists(roomType.RoomTypeId)) return NotFound();
                throw;
            }
            catch (Exception ex)
            {
                // Debug: Log exception
                System.Diagnostics.Debug.WriteLine($"Error updating RoomType: {ex.Message}");
                ModelState.AddModelError("", "An error occurred while updating the room type. Please try again.");
                return View(roomType);
            }
        }

        // GET: RoomType/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();

            var roomType = await _context.RoomTypes
                .AsNoTracking()
                .FirstOrDefaultAsync(m => m.RoomTypeId == id);

            if (roomType == null) return NotFound();

            return View(roomType);
        }

        // POST: RoomType/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var roomType = await _context.RoomTypes.FindAsync(id);
            if (roomType == null) return RedirectToAction(nameof(Index));

            // Không cho xóa nếu còn phòng tham chiếu
            bool inUse = await _context.Rooms.AnyAsync(r => r.RoomTypeId == id);
            if (inUse)
            {
                ModelState.AddModelError(string.Empty, "Cannot delete: this room type is being used by existing rooms.");
                // Trả về lại view Delete với lỗi hiển thị
                return View("Delete", roomType);
            }

            _context.RoomTypes.Remove(roomType);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool RoomTypeExists(int id) =>
            _context.RoomTypes.Any(e => e.RoomTypeId == id);
    }
}
