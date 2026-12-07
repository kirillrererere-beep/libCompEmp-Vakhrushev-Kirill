using System.Collections.ObjectModel;

namespace libCompEmp;

public class ApplicationContext : IDisposable
{
    private bool _disposed;

    public ObservableCollection<Company> Companies { get; }

    public ApplicationContext()
    {
        Companies = new ObservableCollection<Company>();
    }

    public void Dispose()
    {
        if (_disposed)
            return;

        _disposed = true;
        GC.SuppressFinalize(this);
    }
}
