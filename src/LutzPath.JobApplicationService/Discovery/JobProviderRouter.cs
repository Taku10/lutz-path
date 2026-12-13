using LutzPath.JobApplicationService.Models;

namespace LutzPath.JobApplicationService.Discovery;

public class JobProviderRouter(GreenhouseProvider greenhouse, LeverProvider lever) : IJobProvider
{
    public Task<List<Listing>> FetchAsync(Company company, CancellationToken token)
    {
        return company.Provider switch
        {
            "Greenhouse" => greenhouse.FetchAsync(company, token),
            "Lever" => lever.FetchAsync(company, token),
            _ => throw new InvalidOperationException($"Unknown job provider: {company.Provider}")
        };
    }
}
