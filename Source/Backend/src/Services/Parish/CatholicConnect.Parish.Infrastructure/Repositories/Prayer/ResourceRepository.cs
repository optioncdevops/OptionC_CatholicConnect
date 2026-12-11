namespace CatholicConnect.Parish.Infrastructure.Repositories.Prayer
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IResourceRepository for the Parish microservice.
    /// Infrastructure Responsibility:
    /// - Calls Parish.usp_Resource_Get and Parish.usp_Resource_GetFile through IDapperHandler with the parish of UserContextData; only Result DTOs leave this layer.
    /// </summary>
    public class ResourceRepository(IDapperHandler dapperHandler, UserContextData userContext): IResourceRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the resource links and the items of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Catholic Resources tab.
        /// Request Flow: IResourceService.GetResourcesAsync() -> IResourceRepository.GetResourcesAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The procedure returns the links of the Church and of the parish, then the items of the parish.
        /// Repository Interaction: Runs StoredProcedure.ResourceGet through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A ResourcesResult.
        /// </remarks>
        /// <returns>The links and the parish items.</returns>
        public async Task<ResourcesResult> GetResourcesAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            var resources = await dapperHandler.QueryMultipleAsync(StoredProcedure.ResourceGet, parameters, async grid => new ResourcesResult
            {
                Links = [.. await grid.ReadAsync<ResourceItemResult>()],
                ParishResources = [.. await grid.ReadAsync<ResourceItemResult>()]
            }, CommandType.StoredProcedure);
            return resources;
        }

        /// <summary>
        /// Reads the stored file of one resource of the caller's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The file modal of a resource on the Catholic Resources tab.
        /// Request Flow: IResourceService.GetResourceFileAsync() -> IResourceRepository.GetResourceFileAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The procedure returns the row only for a live resource of the caller's parish that has a file (look-up by the primary key).
        /// Repository Interaction: Runs StoredProcedure.ResourceGetFile through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: A ResourceFileResult, or null.
        /// </remarks>
        /// <param name="id">The resource identifier.</param>
        /// <returns>The original and the stored file name, or null.</returns>
        public async Task<ResourceFileResult?> GetResourceFileAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var file = await dapperHandler.QueryFirstOrDefaultAsync<ResourceFileResult>(StoredProcedure.ResourceGetFile, parameters, CommandType.StoredProcedure);
            return file;
        }

        #endregion GET Methods
    }
}
