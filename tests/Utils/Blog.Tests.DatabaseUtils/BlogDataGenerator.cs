using Blog.Domain.Entities;
using Blog.Domain.Entities.Base;
using Blog.Domain.Entities.Enumerators;
using Bogus;

namespace Blog.Tests.DatabaseUtils;

internal static class BlogDataGenerator
{
    static BlogDataGenerator()
    {
        Randomizer.Seed = new Random(8675309);
    }

    public static Action<T> Generate<T>() where T : IEntity => x =>
    {
        switch (x)
        {
            case User user:
                UserGenerator.Populate(user);
                return;
            case Article article:
                ArticleGenerator.Populate(article);
                return;
            case Comment comment:
                CommentGenerator.Populate(comment);
                return;
            case Image image:
                ImageGenerator.Populate(image);
                return;
            default:
                throw new ArgumentOutOfRangeException();
        }
    };

    private static readonly Faker<User> UserGenerator = new Faker<User>()
        .RuleFor(x => x.UserName, x => x.Person.FullName);

    private static readonly Faker<Article> ArticleGenerator = new Faker<Article>()
        .RuleFor(x => x.Status, _ => ArticleStatus.Ready)
        .RuleFor(x => x.Title, x => x.Lorem.Sentence())
        .RuleFor(x => x.Tags, x => [x.PickRandom("c#", "java", "sql")])
        .RuleFor(x => x.Description, x => x.Lorem.Sentence())
        .RuleFor(x => x.Content, x => x.Lorem.Paragraphs(5));

    private static readonly Faker<Comment> CommentGenerator = new Faker<Comment>()
        .RuleFor(x => x.Content, x => x.Lorem.Paragraphs(1));

    private static readonly Faker<Image> ImageGenerator = new Faker<Image>()
        .RuleFor(x => x.Name, x => x.Lorem.Word())
        .RuleFor(x => x.FileName, _ => $"{Guid.NewGuid()}.png")
        .RuleFor(x => x.Bytes, x => x.Random.Long(1, 1024));
}