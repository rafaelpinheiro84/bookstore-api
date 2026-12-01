namespace BookStoreApi.Models;

public record Book
{
    public Guid Id { get; init; }

    public string Title { get; init; } = string.Empty;

    public string Author { get; init; } = string.Empty;

    public string Genre { get; init; } = string.Empty;

    public decimal Price { get; init; }

    public int Stock { get; init; }

    public DateTimeOffset CreatedAt { get; init; }

    public DateTimeOffset? UpdatedAt { get; init; }
}
