namespace XerifeTv.CMS.Modules.Channel.Dtos.Request;

public record ImportChannelsRequestDto(IReadOnlyCollection<CreateChannelRequestDto> Channels);
