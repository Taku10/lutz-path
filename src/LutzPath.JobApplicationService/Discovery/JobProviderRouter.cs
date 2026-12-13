using LutzPath.JobApplicationService.Models;

namespace LutzPath.JobApplicationService.Discovery;

public class JobProviderRouter(GreenhouseProvider greenhouse, LeverProvider lever, AshbyProvider ashby) : IJobProvider
{
    public Task<List<Listing>> FetchAsync(Company company, CancellationToken token)
    {
        return company.Provider switch
        {
            "Greenhouse" => greenhouse.FetchAsync(company, token),
            "Lever" => lever.FetchAsync(company, token),
            "Ashby" => ashby.FetchAsync(company, token),
            _ => throw new InvalidOperationException($"Unknown job provider: {company.Provider}")
        };
    }
}
