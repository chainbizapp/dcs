namespace DCS.Application.Common.Exceptions;

public class AppValidationException : Exception
{
    public AppValidationException(string message) : base(message) { }
}
