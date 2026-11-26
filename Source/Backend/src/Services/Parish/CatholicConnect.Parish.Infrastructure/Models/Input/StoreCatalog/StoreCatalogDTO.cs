namespace CatholicConnect.Parish.Infrastructure.Models.Input.StoreCatalog
{
    /// <summary>
    /// Query of the member catalogue: the shared paging, search (the name or the short description contains the text, the code starts with it) and sort (featured,
    /// the default, name, recent, newest or price), and the category and availability filters. Bound from the query string of StoreCatalogController.GetCatalogItems.
    /// </summary>
    public class StoreCatalogQueryDTO: PagedQueryDTO
    {
        /// <summary>Gets or sets the category the catalogue is filtered by, or null for every category.</summary>
        public int? CategoryId { get; set; }

        /// <summary>Gets or sets the availability the catalogue is filtered by (1 Available, 2 Low Stock, 3 Out Of Stock), or null.</summary>
        public byte? AvailabilityId { get; set; }
    }
}
