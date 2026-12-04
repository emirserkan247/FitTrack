namespace FitTrack.Application.Exceptions;

public abstract class AppException(string message, int statusCode) : Exception(message)
{
    public int StatusCode { get; } = statusCode;
}

public class ConflictException(string message) : AppException(message, 409);
public class UnauthorizedAppException(string message) : AppException(message, 401);
public class NotFoundException(string message) : AppException(message, 404);
public class ValidationAppException(string message) : AppException(message, 400);
/// <summary>İçerik anlaşılamadı (ör. fotoğrafta yemek bulunamadı).</summary>
public class UnprocessableException(string message) : AppException(message, 422);
/// <summary>Dış servis (Open Food Facts, Gemini) geçici olarak ulaşılamıyor.</summary>
public class ExternalServiceException(string message) : AppException(message, 503);
