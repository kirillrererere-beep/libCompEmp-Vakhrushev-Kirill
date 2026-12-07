using libCompEmp;

namespace libCompEmp.Tests;

public abstract class RepositoryTestsBase : IDisposable
{
    private readonly ApplicationContext _context = new();
    protected Repository Repo { get; }
    protected CEFactory Factory { get; }

    protected RepositoryTestsBase()
    {
        Repo = new Repository(_context);
        Factory = new CEFactory(Repo);
    }

    public void Dispose()
    {
        Factory.Dispose();
        _context.Dispose();
        GC.SuppressFinalize(this);
    }
}
