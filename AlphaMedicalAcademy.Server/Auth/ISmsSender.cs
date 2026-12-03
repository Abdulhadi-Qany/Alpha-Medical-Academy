namespace AlphaMedicalAcademy.Server.Auth;

public interface ISmsSender
{
    Task SendAsync(string recipient, string body, CancellationToken cancellationToken);
}