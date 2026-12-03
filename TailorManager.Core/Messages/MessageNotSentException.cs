namespace TailorManager.Core;

// The provider did not take the message (a wrong number, a refused address, or the provider is down).
// MessageService marks the message Failed, and the order goes on (§4).
public class MessageNotSentException(string message, Exception? inner = null) : Exception(message, inner);
