namespace StudioManagement.Services;

// Kayıt başka kayıtlar tarafından kullanıldığı için işlem yapılamadığında fırlatılır.
// ApiExceptionFilter bunu 409 Conflict yanıtına çevirir.
public class ConflictException(string message) : Exception(message);
