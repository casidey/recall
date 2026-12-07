using Recall.Models;
using Supabase.Postgrest.Models;
using static Supabase.Postgrest.Constants;

namespace Recall.Services;

/// <summary>
/// Every Supabase query for one signed-in user. Row-level security limits each query to that user's rows,
/// so no method needs a user filter for reading.
/// </summary>
public sealed class RecallRepository(Supabase.Client db)
{
    private const int PageSize = 1000; // PostgREST's default row limit per request

    public Task<List<Problem>> GetProblemsAsync() => GetAllAsync<Problem>("created_at");

    public Task<List<Review>> GetReviewsAsync() => GetAllAsync<Review>("reviewed_at");

    public Task<List<InboxItem>> GetInboxAsync() => GetAllAsync<InboxItem>("solved_at", Ordering.Descending);

    public async Task<Profile?> GetProfileAsync(Guid userId)
    {
        var response = await db.From<Profile>().Filter("user_id", Operator.Equals, userId.ToString()).Get();
        return response.Models.FirstOrDefault();
    }

    public async Task SaveProfileAsync(Profile profile) => await db.From<Profile>().Upsert(profile);

    public async Task InsertProblemAsync(Problem problem) => await db.From<Problem>().Insert(problem);

    public async Task UpdateProblemAsync(Problem problem) => await db.From<Problem>().Update(problem);

    /// <summary>Deletes a problem; its reviews go with it (on delete cascade).</summary>
    public async Task DeleteProblemAsync(Guid id)
        => await db.From<Problem>().Filter("id", Operator.Equals, id.ToString()).Delete();

    public async Task InsertReviewAsync(Review review) => await db.From<Review>().Insert(review);

    public async Task DeleteReviewAsync(Guid id)
        => await db.From<Review>().Filter("id", Operator.Equals, id.ToString()).Delete();

    public async Task DeleteInboxItemAsync(Guid id)
        => await db.From<InboxItem>().Filter("id", Operator.Equals, id.ToString()).Delete();

    /// <summary>Inserts many rows, 500 per request.</summary>
    public async Task InsertManyAsync<T>(IReadOnlyList<T> rows) where T : BaseModel, new()
    {
        for (var i = 0; i < rows.Count; i += 500)
            await db.From<T>().Insert(rows.Skip(i).Take(500).ToList());
    }

    /// <summary>Removes the user's problems, reviews and inbox. Settings are kept.</summary>
    public async Task DeleteLibraryAsync(Guid userId)
    {
        var id = userId.ToString();
        await db.From<Review>().Filter("user_id", Operator.Equals, id).Delete();
        await db.From<Problem>().Filter("user_id", Operator.Equals, id).Delete();
        await db.From<InboxItem>().Filter("user_id", Operator.Equals, id).Delete();
    }

    private async Task<List<T>> GetAllAsync<T>(string orderBy, Ordering ordering = Ordering.Ascending) where T : BaseModel, new()
    {
        var all = new List<T>();
        for (var from = 0; ; from += PageSize)
        {
            var response = await db.From<T>().Order(orderBy, ordering).Range(from, from + PageSize - 1).Get();
            all.AddRange(response.Models);
            if (response.Models.Count < PageSize) return all;
        }
    }
}
