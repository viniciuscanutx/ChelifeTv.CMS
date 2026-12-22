using XerifeTv.CMS.Modules.Common;
using XerifeTv.CMS.Modules.Content.Dtos.Response;
using XerifeTv.CMS.Modules.Content.Interfaces;
using XerifeTv.CMS.Modules.EpisodeIntro;
using XerifeTv.CMS.Modules.EpisodeIntro.Interfaces;
using XerifeTv.CMS.Modules.Integrations.IntroDb.Dtos;
using XerifeTv.CMS.Modules.Integrations.IntroDb.Services;
using XerifeTv.CMS.Modules.Series.Interfaces;

namespace XerifeTv.CMS.Modules.Content.Intro;

// Falha da TheIntroDB nao e gravada: devolve a copia antiga ou vazio
public class EpisodeIntroService(
    ISeriesRepository _seriesRepository,
    IEpisodeIntroRepository _introRepository,
    IIntroDbService _introDbService) : IEpisodeIntroService
{
    // Limites de duracao aceitos pela TheIntroDB
    private const int MinDurationSeconds = 300;
    private const int MaxDurationSeconds = 21600;

    public async Task<Result<EpisodeIntroContentV2ResponseDto>> GetEpisodeIntroAsync(
        string seriesId, int seasonNumber, int episodeNumber, int durationSeconds)
    {
        try
        {
            var series = await _seriesRepository.GetAsync(seriesId);

            if (series is null || series.Disabled)
                return Result<EpisodeIntroContentV2ResponseDto>.Failure(new("404", "Conteudo nao encontrado"));

            if (string.IsNullOrWhiteSpace(series.TmdbId) && string.IsNullOrWhiteSpace(series.ImdbId))
                return Result<EpisodeIntroContentV2ResponseDto>.Success(EpisodeIntroContentV2ResponseDto.Empty);

            var duration = durationSeconds is >= MinDurationSeconds and <= MaxDurationSeconds ? durationSeconds : 0;
            var introId = EpisodeIntroEntity.BuildId(seriesId, seasonNumber, episodeNumber, duration);
            var stored = await _introRepository.GetAsync(introId);

            if (stored is not null && stored.IsFresh(DateTime.UtcNow))
                return Result<EpisodeIntroContentV2ResponseDto>.Success(EpisodeIntroContentV2ResponseDto.FromEntity(stored));

            var season = await _seriesRepository.GetEpisodesBySeasonAsync(seriesId, seasonNumber, false, episodeNumber);
            if (season is null || season.Episodes.Count == 0)
                return Result<EpisodeIntroContentV2ResponseDto>.Failure(new("404", "Episodio nao encontrado"));

            var segments = await _introDbService.GetEpisodeSegmentsAsync(
                series.TmdbId, series.ImdbId, seasonNumber, episodeNumber, duration);

            if (segments.IsFailure && segments.Error.Code != "404")
                return Result<EpisodeIntroContentV2ResponseDto>.Success(
                    stored is null ? EpisodeIntroContentV2ResponseDto.Empty : EpisodeIntroContentV2ResponseDto.FromEntity(stored));

            var intro = FindFirstValidIntro(segments.Data);
            var entity = new EpisodeIntroEntity
            {
                Id = introId,
                SeriesId = seriesId,
                Season = seasonNumber,
                EpisodeNumber = episodeNumber,
                DurationSeconds = duration,
                StartSeconds = intro is null ? null : (intro.StartMs ?? 0) / 1000d,
                EndSeconds = intro?.EndMs / 1000d
            };
            await _introRepository.UpsertAsync(entity);

            return Result<EpisodeIntroContentV2ResponseDto>.Success(EpisodeIntroContentV2ResponseDto.FromEntity(entity));
        }
        catch (Exception ex)
        {
            return Result<EpisodeIntroContentV2ResponseDto>.Failure(new("500", ex.Message));
        }
    }

    private static GetEpisodeSegmentsResponseDto.SegmentDto? FindFirstValidIntro(GetEpisodeSegmentsResponseDto? segments)
        => segments?.Intro
            .Where(s => s.EndMs > (s.StartMs ?? 0))
            .OrderBy(s => s.StartMs ?? 0)
            .FirstOrDefault();
}
