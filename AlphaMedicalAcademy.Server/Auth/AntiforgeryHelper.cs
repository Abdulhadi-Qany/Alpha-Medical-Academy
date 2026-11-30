namespace AlphaMedicalAcademy.Server.Auth;

public static class AntiforgeryHelper
{
    public static async Task<bool> IsValidAsync(HttpContext context)
    {
        var service = context.RequestServices.GetRequiredService<Microsoft.AspNetCore.Antiforgery.IAntiforgery>();
        try
        {
            await service.ValidateRequestAsync(context);
            return true;
        }
        catch (Microsoft.AspNetCore.Antiforgery.AntiforgeryValidationException)
        {
            return false;
        }
    }
}
