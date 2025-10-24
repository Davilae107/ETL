using DataWarehouseETL.Models;

namespace DataWarehouseETL.Services.Extraction;

public interface IDataExtractionService
{
    Task<List<Customer>> ExtractCustomersAsync();
    Task<List<Product>> ExtractProductsAsync();
    Task<List<Sale>> ExtractSalesAsync();
}
