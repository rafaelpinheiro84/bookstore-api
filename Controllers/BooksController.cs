using System;
using System.Collections.Generic;
using System.Linq;
using BookStoreApi.Models;
using BookStoreApi.Requests;
using Microsoft.AspNetCore.Mvc;

namespace BookStoreApi.Controllers;

[ApiController]
[Route("api/books")]
public class BooksController : ControllerBase
{
    // A lista funciona como uma estante temporária.
    // Os livros são perdidos quando a aplicação é reiniciada.
    private static readonly List<Book> Books = new();

    // Evita que duas requisições alterem a lista ao mesmo tempo.
    private static readonly object BooksLock = new();

    // Você pode adicionar novos gêneros nesta lista.
    private static readonly string[] ValidGenres =
    {
        "ficção",
        "romance",
        "mistério",
        "fantasia",
        "terror",
        "biografia",
        "história"
    };

    // POST /api/books
    [HttpPost]
    public IActionResult Create([FromBody] BookRequest request)
    {
        var errors = ValidateBook(request);

        if (errors.Count > 0)
        {
            return ValidationProblem(
                new ValidationProblemDetails(errors)
            );
        }

        var title = request.Title!.Trim();
        var author = request.Author!.Trim();
        var genre = FindValidGenre(request.Genre)!;

        lock (BooksLock)
        {
            var alreadyExists = Books.Any(book =>
                SameText(book.Title, title) &&
                SameText(book.Author, author)
            );

            if (alreadyExists)
            {
                return Conflict(new
                {
                    message = "Já existe um livro com este título e autor."
                });
            }

            var book = new Book
            {
                Id = Guid.NewGuid(),
                Title = title,
                Author = author,
                Genre = genre,
                Price = request.Price!.Value,
                Stock = request.Stock!.Value,
                CreatedAt = DateTimeOffset.UtcNow,
                UpdatedAt = null
            };

            Books.Add(book);

            return CreatedAtAction(
                nameof(GetById),
                new { id = book.Id },
                book
            );
        }
    }

    // GET /api/books
    // Exemplos:
    // /api/books?title=pequeno
    // /api/books?author=antoine
    // /api/books?genre=ficção
    [HttpGet]
    public IActionResult GetAll(
        [FromQuery] string? title,
        [FromQuery] string? author,
        [FromQuery] string? genre)
    {
        lock (BooksLock)
        {
            IEnumerable<Book> result = Books;

            if (!string.IsNullOrWhiteSpace(title))
            {
                var titleFilter = title.Trim();

                result = result.Where(book =>
                    book.Title.Contains(
                        titleFilter,
                        StringComparison.OrdinalIgnoreCase
                    )
                );
            }

            if (!string.IsNullOrWhiteSpace(author))
            {
                var authorFilter = author.Trim();

                result = result.Where(book =>
                    book.Author.Contains(
                        authorFilter,
                        StringComparison.OrdinalIgnoreCase
                    )
                );
            }

            if (!string.IsNullOrWhiteSpace(genre))
            {
                var genreFilter = genre.Trim();

                result = result.Where(book =>
                    SameText(book.Genre, genreFilter)
                );
            }

            return Ok(result.ToList());
        }
    }

    // GET /api/books/{id}
    [HttpGet("{id}")]
    public IActionResult GetById([FromRoute] Guid id)
    {
        lock (BooksLock)
        {
            var book = Books.FirstOrDefault(book => book.Id == id);

            if (book is null)
            {
                return NotFound(new
                {
                    message = "Livro não encontrado."
                });
            }

            return Ok(book);
        }
    }

    // PUT /api/books/{id}
    [HttpPut("{id}")]
    public IActionResult Update(
        [FromRoute] Guid id,
        [FromBody] BookRequest request)
    {
        var errors = ValidateBook(request);

        if (errors.Count > 0)
        {
            return ValidationProblem(
                new ValidationProblemDetails(errors)
            );
        }

        var title = request.Title!.Trim();
        var author = request.Author!.Trim();
        var genre = FindValidGenre(request.Genre)!;

        lock (BooksLock)
        {
            var existingBook = Books.FirstOrDefault(book => book.Id == id);

            if (existingBook is null)
            {
                return NotFound(new
                {
                    message = "Livro não encontrado."
                });
            }

            var alreadyExists = Books.Any(book =>
                book.Id != id &&
                SameText(book.Title, title) &&
                SameText(book.Author, author)
            );

            if (alreadyExists)
            {
                return Conflict(new
                {
                    message = "Já existe outro livro com este título e autor."
                });
            }

            // Cria uma nova versão do livro, preservando o ID e o CreatedAt.
            var updatedBook = existingBook with
            {
                Title = title,
                Author = author,
                Genre = genre,
                Price = request.Price!.Value,
                Stock = request.Stock!.Value,
                UpdatedAt = DateTimeOffset.UtcNow
            };

            var position = Books.IndexOf(existingBook);

            Books[position] = updatedBook;

            return Ok(updatedBook);
        }
    }

    // DELETE /api/books/{id}
    [HttpDelete("{id}")]
    public IActionResult Delete([FromRoute] Guid id)
    {
        lock (BooksLock)
        {
            var book = Books.FirstOrDefault(book => book.Id == id);

            if (book is null)
            {
                return NotFound(new
                {
                    message = "Livro não encontrado."
                });
            }

            Books.Remove(book);

            return NoContent();
        }
    }

    // Verifica se os campos enviados obedecem às regras.
    private static Dictionary<string, string[]> ValidateBook(
        BookRequest request)
    {
        var errors = new Dictionary<string, string[]>();

        var title = request.Title?.Trim();

        if (string.IsNullOrEmpty(title) ||
            title.Length < 2 ||
            title.Length > 120)
        {
            errors["title"] = new[]
            {
                "O título é obrigatório e deve ter entre 2 e 120 caracteres."
            };
        }

        var author = request.Author?.Trim();

        if (string.IsNullOrEmpty(author) ||
            author.Length < 2 ||
            author.Length > 120)
        {
            errors["author"] = new[]
            {
                "O autor é obrigatório e deve ter entre 2 e 120 caracteres."
            };
        }

        if (FindValidGenre(request.Genre) is null)
        {
            errors["genre"] = new[]
            {
                "Informe um gênero válido: " +
                string.Join(", ", ValidGenres) + "."
            };
        }

        if (request.Price is null)
        {
            errors["price"] = new[]
            {
                "O preço é obrigatório."
            };
        }
        else if (request.Price < 0)
        {
            errors["price"] = new[]
            {
                "O preço não pode ser negativo."
            };
        }

        if (request.Stock is null)
        {
            errors["stock"] = new[]
            {
                "O estoque é obrigatório."
            };
        }
        else if (request.Stock < 0)
        {
            errors["stock"] = new[]
            {
                "O estoque não pode ser negativo."
            };
        }

        return errors;
    }

    // Procura o gênero informado na lista de gêneros permitidos.
    private static string? FindValidGenre(string? genre)
    {
        if (string.IsNullOrWhiteSpace(genre))
        {
            return null;
        }

        var trimmedGenre = genre.Trim();

        return ValidGenres.FirstOrDefault(validGenre =>
            SameText(validGenre, trimmedGenre)
        );
    }

    // Compara textos sem diferenciar maiúsculas e minúsculas.
    private static bool SameText(string first, string second)
    {
        return string.Equals(
            first,
            second,
            StringComparison.OrdinalIgnoreCase
        );
    }
}
