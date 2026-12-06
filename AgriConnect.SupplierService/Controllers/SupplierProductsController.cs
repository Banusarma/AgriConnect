
using AgriConnect.SupplierService.Data;
using AgriConnect.SupplierService.DTOs;
using AgriConnect.SupplierService.Models;
using AgriConnect.SupplierService.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace AgriConnect.SupplierService.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class SupplierProductsController : ControllerBase
    {
        private readonly SupplierDbContext _context;
        private readonly ActivityLogger _activityLogger;

        public SupplierProductsController(
            SupplierDbContext context,
            ActivityLogger activityLogger)
        {
            _context = context;
            _activityLogger = activityLogger;
        }

        // Get authenticated Supplier ID from JWT.
        private int? GetCurrentSupplierId()
        {
            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (int.TryParse(userId, out int id) && id > 0)
                return id;

            return null;
        }

        // POST: api/SupplierProducts
        // Suppliers can create their own products.
        [Authorize(Roles = "Supplier")]
        [HttpPost]
        public async Task<IActionResult> CreateSupplierProduct(
            [FromBody] CreateSupplierProductRequest request)
        {
            int? supplierId = GetCurrentSupplierId();

            if (supplierId == null)
                return Forbid();

            if (request.SupplierId != supplierId.Value)
                return Forbid();

            var supplier = await _context.Suppliers
                .FirstOrDefaultAsync(s =>
                    s.SupplierId == supplierId.Value &&
                    s.IsActive);

            if (supplier == null)
                return Forbid();

            var product = new SupplierProduct
            {
                SupplierId = supplier.SupplierId,
                ProductName = request.ProductName.Trim(),
                Category = request.Category?.Trim(),
                Description = request.Description?.Trim(),
                Unit = request.Unit.Trim(),
                UnitPrice = request.UnitPrice,
                AvailableStock = request.AvailableStock,
                IsAvailable = true,
                CreatedAt = DateTime.UtcNow
            };

            _context.SupplierProducts.Add(product);

            await _context.SaveChangesAsync();

            await _activityLogger.LogActivityAsync(
                supplier.SupplierId,
                "Supplier",
                "Product Creation",
                $"Supplier created product: {product.ProductName}.");

            return CreatedAtAction(
                nameof(GetSupplierProductById),
                new { id = product.ProductId },
                new
                {
                    Message = "Supplier product created successfully.",
                    product.ProductId,
                    product.SupplierId,
                    product.ProductName,
                    product.Category,
                    product.Description,
                    product.Unit,
                    product.UnitPrice,
                    product.AvailableStock,
                    product.IsAvailable,
                    product.CreatedAt
                });
        }

        // GET: api/SupplierProducts
        // All authenticated roles can view available products.
        [Authorize(Roles = "Farmer,Supplier,Officer,Admin")]
        [HttpGet]
        public async Task<IActionResult> GetAllSupplierProducts()
        {
            var products = await _context.SupplierProducts
                .AsNoTracking()
                .Where(p => p.IsAvailable)
                .Select(p => new
                {
                    p.ProductId,
                    p.SupplierId,
                    p.ProductName,
                    p.Category,
                    p.Description,
                    p.Unit,
                    p.UnitPrice,
                    p.AvailableStock,
                    p.IsAvailable,
                    p.CreatedAt
                })
                .ToListAsync();

            return Ok(products);
        }

        // GET: api/SupplierProducts/supplier/5
        // Suppliers can view their own products.
        // Other authorized roles can view products by supplier.
        [Authorize(Roles = "Farmer,Supplier,Officer,Admin")]
        [HttpGet("supplier/{supplierId}")]
        public async Task<IActionResult> GetProductsBySupplier(
            int supplierId)
        {
            if (supplierId <= 0)
                return BadRequest(new
                {
                    Message = "Invalid supplier ID."
                });

            if (User.IsInRole("Supplier") &&
                GetCurrentSupplierId() != supplierId)
            {
                return Forbid();
            }

            var supplierExists = await _context.Suppliers
                .AnyAsync(s =>
                    s.SupplierId == supplierId &&
                    s.IsActive);

            if (!supplierExists)
            {
                return NotFound(new
                {
                    Message = "Active supplier not found."
                });
            }

            var products = await _context.SupplierProducts
                .AsNoTracking()
                .Where(p => p.SupplierId == supplierId)
                .Select(p => new
                {
                    p.ProductId,
                    p.SupplierId,
                    p.ProductName,
                    p.Category,
                    p.Description,
                    p.Unit,
                    p.UnitPrice,
                    p.AvailableStock,
                    p.IsAvailable,
                    p.CreatedAt
                })
                .ToListAsync();

            return Ok(products);
        }

        // GET: api/SupplierProducts/5
        [Authorize(Roles = "Farmer,Supplier,Officer,Admin")]
        [HttpGet("{id}")]
        public async Task<IActionResult> GetSupplierProductById(int id)
        {
            if (id <= 0)
                return BadRequest(new
                {
                    Message = "Invalid product ID."
                });

            var product = await _context.SupplierProducts
                .AsNoTracking()
                .Where(p =>
                    p.ProductId == id &&
                    p.IsAvailable)
                .Select(p => new
                {
                    p.ProductId,
                    p.SupplierId,
                    p.ProductName,
                    p.Category,
                    p.Description,
                    p.Unit,
                    p.UnitPrice,
                    p.AvailableStock,
                    p.IsAvailable,
                    p.CreatedAt
                })
                .FirstOrDefaultAsync();

            if (product == null)
            {
                return NotFound(new
                {
                    Message = "Available supplier product not found."
                });
            }

            if (User.IsInRole("Supplier") &&
                GetCurrentSupplierId() != product.SupplierId)
            {
                return Forbid();
            }

            return Ok(product);
        }

        // PUT: api/SupplierProducts/5
        // Only the owning Supplier can update the product.
        [Authorize(Roles = "Supplier")]
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateSupplierProduct(
            int id,
            [FromBody] UpdateSupplierProductRequest request)
        {
            int? supplierId = GetCurrentSupplierId();

            if (supplierId == null)
                return Forbid();

            if (id <= 0)
                return BadRequest(new
                {
                    Message = "Invalid product ID."
                });

            var product = await _context.SupplierProducts
                .FirstOrDefaultAsync(p =>
                    p.ProductId == id);

            if (product == null)
            {
                return NotFound(new
                {
                    Message = "Supplier product not found."
                });
            }

            if (product.SupplierId != supplierId.Value)
                return Forbid();

            var supplierIsActive = await _context.Suppliers
                .AnyAsync(s =>
                    s.SupplierId == supplierId.Value &&
                    s.IsActive);

            if (!supplierIsActive)
                return Forbid();

            product.ProductName = request.ProductName.Trim();
            product.Category = request.Category?.Trim();
            product.Description = request.Description?.Trim();
            product.Unit = request.Unit.Trim();
            product.UnitPrice = request.UnitPrice;
            product.AvailableStock = request.AvailableStock;
            product.IsAvailable = request.IsAvailable;

            await _context.SaveChangesAsync();

            await _activityLogger.LogActivityAsync(
                supplierId.Value,
                "Supplier",
                "Product Update",
                $"Supplier updated product: {product.ProductName}.");

            return Ok(new
            {
                Message = "Supplier product updated successfully.",
                product.ProductId,
                product.SupplierId,
                product.ProductName,
                product.Category,
                product.Description,
                product.Unit,
                product.UnitPrice,
                product.AvailableStock,
                product.IsAvailable,
                product.CreatedAt
            });
        }

        // DELETE: api/SupplierProducts/5
        // Only the owning Supplier can delete the product.
        [Authorize(Roles = "Supplier")]
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteSupplierProduct(int id)
        {
            int? supplierId = GetCurrentSupplierId();

            if (supplierId == null)
                return Forbid();

            if (id <= 0)
                return BadRequest(new
                {
                    Message = "Invalid product ID."
                });

            var product = await _context.SupplierProducts
                .FirstOrDefaultAsync(p =>
                    p.ProductId == id);

            if (product == null)
            {
                return NotFound(new
                {
                    Message = "Supplier product not found."
                });
            }

            if (product.SupplierId != supplierId.Value)
                return Forbid();

            _context.SupplierProducts.Remove(product);

            await _context.SaveChangesAsync();

            await _activityLogger.LogActivityAsync(
                supplierId.Value,
                "Supplier",
                "Product Deletion",
                $"Supplier deleted product: {product.ProductName}.");

            return Ok(new
            {
                Message = "Supplier product deleted successfully."
            });
        }
    }
}
