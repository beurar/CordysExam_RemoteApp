using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using ProductSalesReport.Data;
using ProductSalesReport.Models;
using System.Linq;

namespace ProductSalesReport.Controllers
{
    public class ReportsController : Controller
    {
        private readonly AppDbContext _db;

        public ReportsController(AppDbContext db)
        {
            _db = db;
        }

        // StoreDailyTotal
        [HttpGet]
        public IActionResult StoreDailyTotal(int? storeId, int? productId, int? month, int? year)
        {
            var vm = new StoreDailyTotalViewModel
            {
                SelectedStoreId = storeId ?? 0,
                SelectedProductId = productId ?? 0,
                Month = month ?? DateTime.Today.Month,
                Year = year ?? DateTime.Today.Year
            };

            // Populate dropdowns
            vm.PopulateStoreSelectList(_db.Stores.ToList());
            vm.PopulateProductSelectList(_db.Products.ToList());
            vm.PopulateMonthYearLists();

            var firstOfMonth = new DateOnly(vm.Year, vm.Month, 1);
            var lastOfMonth = firstOfMonth.AddMonths(1).AddDays(-1);

            var salesQuery = _db.ProductSales
                .Include(s => s.Product)
                .Include(s => s.Store)
                .AsQueryable();

            if (vm.SelectedStoreId != 0)
                salesQuery = salesQuery.Where(s => s.StoreId == vm.SelectedStoreId);

            if (vm.SelectedProductId != 0)
                salesQuery = salesQuery.Where(s => s.ProductId == vm.SelectedProductId);

            salesQuery = salesQuery.Where(s => s.SaleDate >= firstOfMonth && s.SaleDate <= lastOfMonth);

            // Calendar data
            vm.CalendarData = salesQuery
                .GroupBy(s => s.SaleDate)
                .Select(g => new CalendarDay
                {
                    Date = g.Key,
                    SalesCount = g.Sum(x => x.Quantity)
                })
                .ToList();

            vm.MaxSalesForHeatmap = vm.CalendarData.Any() ? vm.CalendarData.Max(x => x.SalesCount) : 1;

            // Detailed sales for table
            vm.SalesForSelectedDayOrRange = salesQuery
                .Select(s => new ProductSale
                {
                    SaleId = s.SaleId,
                    ProductId = s.ProductId,
                    StoreId = s.StoreId,
                    SaleDate = s.SaleDate,
                    Quantity = s.Quantity,
                    Product = s.Product,
                    Store = s.Store
                })
                .ToList();

            // Product subtotals
            vm.ProductSubtotals = salesQuery
                .GroupBy(s => s.Product.Description)
                .Select(g => new ProductSubtotalVM
                {
                    Product = g.Key,
                    TotalQuantity = g.Sum(x => x.Quantity),
                    UnitPrice = g.First().Product.Price,
                    TotalValue = g.Sum(x => x.Quantity * x.Product.Price)
                })
                .ToList();

            return View(vm);
        }


        [HttpGet]
        public IActionResult GetSalesForDates(int? storeId, int? productId, [FromQuery] List<DateOnly> dates, int? month, int? year)
        {
            var query = _db.ProductSales
                .Include(s => s.Product)
                .Include(s => s.Store)
                .AsQueryable();

            if (storeId.HasValue && storeId.Value != 0)
                query = query.Where(s => s.StoreId == storeId.Value);

            if (productId.HasValue && productId.Value != 0)
                query = query.Where(s => s.ProductId == productId.Value);

            if (dates != null && dates.Any())
            {
                query = query.Where(s => dates.Contains(s.SaleDate));
            }
            else
            {
                // If no dates selected, use month/year from query or default to current month
                var m = month ?? DateTime.Today.Month;
                var y = year ?? DateTime.Today.Year;
                query = query.Where(s => s.SaleDate.Month == m && s.SaleDate.Year == y);
            }

            var sales = query
                .Select(s => new
                {
                    id = s.SaleId,
                    product = s.Product.Description,
                    store = s.Store.Name,
                    saleDate = s.SaleDate.ToString("yyyy-MM-dd"),
                    quantity = s.Quantity,
                    unitPrice = s.Product.Price
                })
                .ToList();

            var subtotals = query
                .GroupBy(s => s.Product.Description)
                .Select(g => new ProductSubtotalVM
                {
                    Product = g.Key,
                    TotalQuantity = g.Sum(x => x.Quantity),
                    TotalValue = g.Sum(x => x.Quantity * x.Product.Price)
                })
                .ToList();

            return Json(new
            {
                sales,
                subtotals
            });
        }


        // ProductSubtotals
        public IActionResult ProductSubtotals()
        {
            var data = _db.ProductSales
                .Include(s => s.Product)
                .GroupBy(s => s.Product.Description)
                .Select(g => new ProductSubtotalVM
                {
                    Product = g.Key,
                    TotalQuantity = g.Sum(x => x.Quantity),
                    TotalValue = g.Sum(x => x.Quantity * x.Product.Price)
                })
                .ToList();

            return View(data);
        }

    }
}
