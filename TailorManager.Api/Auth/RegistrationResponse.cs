namespace TailorManager.Api.Auth;

// GET /auth/registration: true when someone without a token can register (a new shop with no employees yet).
public record RegistrationResponse(bool Open);
