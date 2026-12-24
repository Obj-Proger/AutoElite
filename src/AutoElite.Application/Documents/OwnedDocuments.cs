namespace AutoElite.Application.Documents;

/// <summary>Deletes the documents of a record together with the record.</summary>
internal sealed class OwnedDocuments(
    IDocumentQueries documentQueries, IDocumentRepository documentRepository, TimeProvider timeProvider)
{
    /// <summary>Deletes every document attached to the record; the files go once the change is saved.</summary>
    /// <param name="owner">The record.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    public async Task DeleteAllAsync(EntityReference owner, CancellationToken cancellationToken)
    {
        var items = await documentQueries.GetByOwnerAsync(owner, cancellationToken);
        if (items.Count == 0)
            return;

        var utcNow = timeProvider.GetUtcNow().UtcDateTime;
        foreach (var document in await documentRepository.GetByIdsAsync([.. items.Select(item => item.Id)], cancellationToken))
        {
            if (document.Delete(utcNow).IsSuccess)
                documentRepository.Remove(document);
        }
    }
}
