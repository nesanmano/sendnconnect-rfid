namespace CardManagement.Api.Models.DTOs.Cards;

/// <summary>What a badge tap resolves to: the card and the details of the person holding it.</summary>
public sealed class CardLookupResponse
{
    public string CardId { get; set; } = string.Empty;
    public string Uid { get; set; } = string.Empty;
    public string? CardCustomData { get; set; }

    /// <summary>Null when the card has no holder, or the holder was deactivated.</summary>
    public CardLookupHolder? Holder { get; set; }
}

public sealed class CardLookupHolder
{
    public string Id { get; set; } = string.Empty;
    public string? ExternalId { get; set; }
    public string DisplayName { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string? CustomData { get; set; }
}
