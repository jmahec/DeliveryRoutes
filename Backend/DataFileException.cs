namespace Backend;

/// <summary>Raised when an input file (or the start position) has problems. Carries every message found.</summary>
public class DataFileException : Exception
{
    public IReadOnlyList<string> Errors { get; }

    public DataFileException(IEnumerable<string> errors)
        : base(string.Join(Environment.NewLine, errors))
    {
        Errors = errors.ToList();
    }

    public DataFileException(string error) : this(new[] { error })
    {
    }
}
