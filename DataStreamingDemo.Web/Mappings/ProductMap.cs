using System.Globalization;
using CsvHelper.Configuration;
using DataStreamingDemo.Models;

namespace DataStreamingDemo.Web.Mappings
{
    public class ProductMap : ClassMap<Product>
    {
        public static readonly ProductMap Instance = new();
        public ProductMap()
        {
            AutoMap(CultureInfo.InvariantCulture);
            Map(m => m.Index).Name("Index");
            Map(m => m.Name).Name("Name");
            Map(m => m.Description).Name("Description");
            Map(m => m.Brand).Name("Brand");
            Map(m => m.Category).Name("Category");
            Map(m => m.Price).Name("Price");
            Map(m => m.Currency).Name("Currency");
            Map(m => m.Stock).Name("Stock");
            Map(m => m.EAN).Name("EAN");
            Map(m => m.Colour).Name("Color");
            Map(m => m.Size).Name("Size");
            Map(m => m.Availability).Name("Availability");
            Map(m => m.InternalId).Name("Internal ID");
        }
    }
}