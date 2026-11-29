namespace XerifeTv.CMS.Modules.Content.Dtos.Response;

public record CompanyContentV2ResponseDto(string Name, string? LogoURL);

public record TrailerContentV2ResponseDto(string YoutubeId, string Name, string Type, string? PublishedAt);
