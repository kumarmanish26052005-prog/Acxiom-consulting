namespace AcxiomCRM.Services;

public class DomainException(string message, int status = 400, string field = "") : Exception(message)
{
    public int Status { get; } = status;
    public string Field { get; } = field;
}
