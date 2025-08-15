using System.Text;
using System.Text.Json;
using CsvHelper;
using CsvHelper.Configuration;
using DataStreamingDemo.Controllers;
using DataStreamingDemo.Models;
using DataStreamingDemo.Web.Mappings;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Options;

namespace DataStreamingDemo.Tests
{
    public class DataStreamingDemoTests
    {
        private static (string Root, string FilePath) CreateTempCsv(int rows)
        {
            var root = Path.Combine(Path.GetTempPath(), "dst_demo_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            var appData = Path.Combine(root, "App_Data");
            Directory.CreateDirectory(appData);
            var filePath = Path.Combine(appData, "products-100000.csv");

            using var sw = new StreamWriter(filePath, false, new UTF8Encoding(false));
            sw.WriteLine("Index,Name,Description,Brand,Category,Price,Currency,Stock,EAN,Color,Size,Availability,Internal ID");
            for (int i = 1; i <= rows; i++)
            {
                sw.WriteLine($"{i},Product {i},Desc {i},Brand {i},Category,{i % 100 + 0.99},USD,{i % 50},000000000000{i:D5},Red,L,in_stock,{Guid.NewGuid()}");
            }
            sw.Flush();

            return (root, filePath);
        }

        private sealed class FakeEnv : IWebHostEnvironment
        {
            public string ApplicationName { get; set; } = "Tests";
            public IFileProvider WebRootFileProvider { get; set; } = default!;
            public string WebRootPath { get; set; } = "";
            public string EnvironmentName { get; set; } = "Development";
            public string ContentRootPath { get; set; } = "";
            public IFileProvider ContentRootFileProvider { get; set; } = default!;
        }

        [Fact]
        public async Task GetAll_NoFile_Returns_NoContent()
        {
            var env = new FakeEnv { ContentRootPath = Path.Combine(Path.GetTempPath(), "dst_demo_missing_" + Guid.NewGuid().ToString("N")) };
            var options = Options.Create(new DemoOptions());
            var controller = new ProductsController(options);
            controller.ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() };

            var result = await controller.GetAll(env, CancellationToken.None, take: 10);

            Assert.IsType<NoContentResult>(result);
        }

        [Theory]
        [InlineData(100, null, 100)]
        [InlineData(100, 25, 25)]
        [InlineData(5, 10, 5)]
        public async Task GetAll_Returns_List_With_Expected_Count(int rows, int? take, int expected)
        {
            var (root, _) = CreateTempCsv(rows);
            try
            {
                var env = new FakeEnv { ContentRootPath = root };
                var options = Options.Create(new DemoOptions());
                var ctx = new DefaultHttpContext();
                var controller = new ProductsController(options)
                {
                    ControllerContext = new ControllerContext { HttpContext = ctx }
                };

                var result = await controller.GetAll(env, CancellationToken.None, take);
                var ok = Assert.IsType<OkObjectResult>(result);
                var list = Assert.IsAssignableFrom<IEnumerable<Product>>(ok.Value);
                Assert.Equal(expected, list.Count());

                Assert.True(ctx.Response.Headers.ContainsKey("X-Elapsed-Milliseconds"));
                Assert.True(long.TryParse(ctx.Response.Headers["X-Elapsed-Milliseconds"], out var elapsed));
                Assert.True(elapsed >= 0);
            }
            finally
            {
                if (Directory.Exists(root)) Directory.Delete(root, true);
            }
        }

        [Fact]
        public async Task StreamAll_Writes_Ndjson_With_Correct_ContentType_And_LineCount()
        {
            var (root, _) = CreateTempCsv(50);
            try
            {
                var env = new FakeEnv { ContentRootPath = root };
                var options = Options.Create(new DemoOptions());
                var controller = new ProductsController(options);

                var http = new DefaultHttpContext();
                using var body = new MemoryStream();
                http.Response.Body = body;
                controller.ControllerContext = new ControllerContext { HttpContext = http };

                var result = await controller.StreamAll(env, CancellationToken.None);
                Assert.IsType<EmptyResult>(result);

                http.Response.Body.Seek(0, SeekOrigin.Begin);
                using var sr = new StreamReader(http.Response.Body, Encoding.UTF8);
                var text = await sr.ReadToEndAsync();

                Assert.Equal("application/x-ndjson; charset=utf-8", http.Response.ContentType);
                Assert.Equal(200, http.Response.StatusCode);

                var lines = text.Split('\n', StringSplitOptions.RemoveEmptyEntries);
                Assert.True(lines.Length >= 50);

                using var doc = JsonDocument.Parse(lines[0]);
                Assert.True(doc.RootElement.TryGetProperty("Index", out _) || doc.RootElement.TryGetProperty("index", out _));
            }
            finally
            {
                if (Directory.Exists(root)) Directory.Delete(root, true);
            }
        }

        [Fact]
        public async Task CsvParsing_Via_Map_Matches_First_Row()
        {
            var (root, file) = CreateTempCsv(1);
            try
            {
                using var fs = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.Read);
                using var reader = new StreamReader(fs);
                using var csv = new CsvReader(reader, new CsvConfiguration(System.Globalization.CultureInfo.InvariantCulture)
                {
                    DetectDelimiter = true,
                    TrimOptions = TrimOptions.Trim
                });
                csv.Context.RegisterClassMap(ProductMap.Instance);
                var records = csv.GetRecords<Product>().ToList();

                Assert.Single(records);
                Assert.Equal(1, records[0].Index);
                Assert.Equal("Product 1", records[0].Name);
                Assert.Equal("Brand 1", records[0].Brand);
                Assert.Equal("USD", records[0].Currency);
            }
            finally
            {
                if (Directory.Exists(root)) Directory.Delete(root, true);
            }
        }
    }
}
