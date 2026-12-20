namespace YMH219_Chatbot;

// Konuşma geçmişindeki tek bir mesaj. Rol: "user" veya "model"
public record Mesaj(string Rol, string Metin);