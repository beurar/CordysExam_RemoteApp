using Microsoft.AspNetCore.Mvc.Rendering;
using System;
using System.Collections.Generic;
using System.Linq;

namespace ProductSalesReport.Models
{
    public class StoreDailyTotalViewModel
    {
        // Selection
        public int? SelectedStoreId { get; set; }

        // Date selection
        public int Month { get; set; } = DateTime.Today.Month;
        public int Year { get; set; } = DateTime.Today.Year;
        public bool UseRange { get; set; }
        public DateOnly? SelectedDate { get; set; }
        public DateOnly? StartDate { get; set; }
        public DateOnly? EndDate { get; set; }

        // Calendar data
        public List<CalendarDay> CalendarData { get; set; } = new();
        public int MaxSalesForHeatmap { get; set; }

        // Store list
        public List<Store> Stores { get; set; } = new();
        public SelectList StoreSelectList { get; set; } = new SelectList(Enumerable.Empty<Store>(), "StoreId", "Name");

        // Detailed sales grid
        public List<ProductSale> SalesForSelectedDayOrRange { get; set; } = new();

        // Subtotals
        public List<ProductSubtotalVM> ProductSubtotals { get; set; } = new();

        // Dropdowns
        public SelectList MonthSelectList { get; set; }
        public SelectList YearSelectList { get; set; }

        // Selected Product
        public int? SelectedProductId { get; set; }
        public SelectList ProductSelectList { get; set; } = new SelectList(Enumerable.Empty<Product>(), "ProductId", "Description");

        public void PopulateProductSelectList(IEnumerable<Product> products)
        {
            var allProducts = new List<Product> { new Product { ProductId = 0, Description = "All Products" } };
            allProducts.AddRange(products);
            ProductSelectList = new SelectList(allProducts, "ProductId", "Description", SelectedProductId ?? 0);
        }


        public void PopulateStoreSelectList(IEnumerable<Store> stores)
        {
            var allStores = new List<Store>
            {
                new Store { StoreId = 0, Name = "All Stores" }
            };
            allStores.AddRange(stores);
            StoreSelectList = new SelectList(allStores, "StoreId", "Name", SelectedStoreId ?? 0);
        }

        public void PopulateMonthYearLists()
        {
            MonthSelectList = new SelectList(
                Enumerable.Range(1, 12)
                          .Select(m => new { Value = m, Text = System.Globalization.CultureInfo.CurrentCulture.DateTimeFormat.GetMonthName(m) }),
                "Value",
                "Text",
                Month
            );

            YearSelectList = new SelectList(
                Enumerable.Range(Year - 5, 11)
                          .Select(y => new { Value = y, Text = y.ToString() }),
                "Value",
                "Text",
                Year
            );
        }

        /// <summary>
        /// Helper to calculate grand totals from subtotals
        /// </summary>
        public (int totalQuantity, decimal totalValue) GetGrandTotals()
        {
            int totalQty = ProductSubtotals.Sum(s => s.TotalQuantity);
            decimal totalVal = ProductSubtotals.Sum(s => s.TotalValue);
            return (totalQty, totalVal);
        }
    }

    public class CalendarDay
    {
        public DateOnly Date { get; set; }
        public int SalesCount { get; set; }
    }

    public class ProductSubtotalVM
    {
        public string Product { get; set; } = "";
        public int TotalQuantity { get; set; }
        public decimal UnitPrice { get; set; } // optional: price per item
        public decimal TotalValue { get; set; }
    }
}
