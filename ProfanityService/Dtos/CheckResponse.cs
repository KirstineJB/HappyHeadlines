namespace ProfanityService.Dtos;
public record Hit(string word, int index);
public record CheckResponse(bool isClean, List<Hit> hits);