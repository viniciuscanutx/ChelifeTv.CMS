using XerifeTv.CMS.Modules.Abstractions.Interfaces;
using XerifeTv.CMS.Modules.Common;
using XerifeTv.CMS.Modules.Franchise.Interfaces;
using XerifeTv.CMS.Modules.Integrations.Webhook.Enums;
using XerifeTv.CMS.Modules.Integrations.Webhook.Interfaces;
using XerifeTv.CMS.Modules.Movie.Dtos.Request;
using XerifeTv.CMS.Modules.Movie.Dtos.Response;
using XerifeTv.CMS.Modules.Movie.Interfaces;
using XerifeTv.CMS.Modules.Movie.Specifications;

using XerifeTv.CMS.Modules.Integrations.Imdb.Dtos;
using XerifeTv.CMS.Modules.Integrations.Imdb.Services;

namespace XerifeTv.CMS.Modules.Movie;

public sealed class MovieService(
    IMovieRepository _repository,
    IWebhookService _webhookService,
    IFranchiseService _franchiseService,
    IImdbService _imdbService,
    ICacheService _cacheService) : IMovieService
{
    public async Task<Result<PagedList<GetMovieResponseDto>>> GetAsync(int currentPage, int limit)
    {
        try
        {
            var response = await _repository.GetAsync(currentPage, limit);

            var result = new PagedList<GetMovieResponseDto>(
              response.CurrentPage,
              response.TotalPageCount,
              response.Items.Select(GetMovieResponseDto.FromEntity));

            return Result<PagedList<GetMovieResponseDto>>.Success(result);
        }
        catch (Exception ex)
        {
            var error = new Error("500", ex.InnerException?.Message ?? ex.Message);
            return Result<PagedList<GetMovieResponseDto>>.Failure(error);
        }
    }

    public async Task<Result<GetMovieResponseDto?>> GetAsync(string id)
    {
        try
        {
            var response = await _repository.GetAsync(id);

            if (response is null)
                return Result<GetMovieResponseDto?>
                  .Failure(new Error("404", "Conteudo nao encontrado"));

            return Result<GetMovieResponseDto?>
              .Success(GetMovieResponseDto.FromEntity(response));
        }
        catch (Exception ex)
        {
            var error = new Error("500", ex.InnerException?.Message ?? ex.Message);
            return Result<GetMovieResponseDto?>.Failure(error);
        }
    }

    public async Task<Result<GetMovieResponseDto?>> GetByImdbIdAsync(string imdbId)
    {
        try
        {
            var response = await _repository.GetByImdbIdAsync(imdbId);

            if (response is null)
                return Result<GetMovieResponseDto?>
                  .Failure(new Error("404", "Conteudo nao encontrado"));

            return Result<GetMovieResponseDto?>
              .Success(GetMovieResponseDto.FromEntity(response));
        }
        catch (Exception ex)
        {
            var error = new Error("500", ex.InnerException?.Message ?? ex.Message);
            return Result<GetMovieResponseDto?>.Failure(error);
        }
    }

    public async Task<Result<string>> CreateAsync(CreateMovieRequestDto dto)
    {
        try
        {
            var entity = dto.ToEntity();
            var imdbIdSpec = new UniqueImdbIdSpecification(_repository);

            if (!await imdbIdSpec.IsSatisfiedByAsync(entity))
                return Result<string>.Failure(
                  new Error("409", $"Filme nao cadastrado. Imdb ID {entity.ImdbId} duplicado"));

            var response = await _repository.CreateAsync(entity);
            // Cadastro aparece no app/site sem esperar o cache da API de conteúdo expirar
            await _cacheService.InvalidateContentAsync();

            _ = Task.Run(() => _webhookService.DispacthWebhooksByTriggerEventAsync(EWebhookTriggerEvent.MOVIE_PUBLISHED, response));

            return Result<string>.Success(response);
        }
        catch (Exception ex)
        {
            var error = new Error("500", ex.InnerException?.Message ?? ex.Message);
            return Result<string>.Failure(error);
        }
    }

    public async Task<Result<string>> UpdateAsync(UpdateMovieRequestDto dto)
    {
        try
        {
            var entity = dto.ToEntity();
            var response = await _repository.GetAsync(entity.Id);

            if (response is null)
                return Result<string>.Failure(new Error("404", "Conteudo nao encontrado"));

            var imdbIdSpec = new UniqueImdbIdSpecification(_repository);

            if (!await imdbIdSpec.IsSatisfiedByAsync(entity))
                return Result<string>.Failure(
                  new Error("409", $"Filme nao atualizado. Imdb ID {entity.ImdbId} duplicado"));

            entity.CreateAt = response.CreateAt;
            await _repository.UpdateAsync(entity);
            await _cacheService.InvalidateContentAsync();
            return Result<string>.Success(entity.Id);
        }
        catch (Exception ex)
        {
            var error = new Error("500", ex.InnerException?.Message ?? ex.Message);
            return Result<string>.Failure(error);
        }
    }

    public async Task<Result<bool>> DeleteAsync(string id)
    {
        try
        {
            var response = await _repository.GetAsync(id);

            if (response is null)
                return Result<bool>.Failure(new Error("404", "Conteudo nao encontrado"));

            await _repository.DeleteAsync(id);
            await _cacheService.InvalidateContentAsync();
            return Result<bool>.Success(true);
        }
        catch (Exception ex)
        {
            var error = new Error("500", ex.InnerException?.Message ?? ex.Message);
            return Result<bool>.Failure(error);
        }
    }

    public async Task<Result<PagedList<GetMovieResponseDto>>> GetByFilterAsync(GetMoviesByFilterRequestDto dto)
    {
        try
        {
            if (dto.Filter == Enums.EMovieSearchFilter.FRANCHISE)
            {
                var franchiseResult = await _franchiseService.GetByNameAsync(dto.Search);

                if (franchiseResult.IsFailure)
                    return Result<PagedList<GetMovieResponseDto>>.Success(new PagedList<GetMovieResponseDto>(0, 0, []));

                dto.Search = franchiseResult.Data!.Id;
            }

            var response = await _repository.GetByFilterAsync(dto);

            var result = new PagedList<GetMovieResponseDto>(
              response.CurrentPage,
              response.TotalPageCount,
              response.Items.Select(GetMovieResponseDto.FromEntity));

            return Result<PagedList<GetMovieResponseDto>>.Success(result);
        }
        catch (Exception ex)
        {
            var error = new Error("500", ex.InnerException?.Message ?? ex.Message);
            return Result<PagedList<GetMovieResponseDto>>.Failure(error);
        }
    }

    public async Task<Result<int>> BatchAddMoviesAsync(BatchMoviesRequestDto dto, Func<BatchProgressReport, Task>? onProgress = null)
    {
        try
        {
            var imdbIds = (dto.ImdbIdsText ?? string.Empty)
                .Split(new[] { "\r\n", "\r", "\n" }, StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);

            // Linha em branco conta: mantém cada link no seu filme
            var videoUrls = (dto.VideoUrlsText ?? string.Empty)
                .Split(new[] { "\r\n", "\r", "\n" }, StringSplitOptions.TrimEntries);

            var altVideoUrls = (dto.AlternativeVideoUrlsText ?? string.Empty)
                .Split(new[] { "\r\n", "\r", "\n" }, StringSplitOptions.TrimEntries);

            var parentalRatings = (dto.ParentalRatingsText ?? string.Empty)
                .Split(new[] { "\r\n", "\r", "\n" }, StringSplitOptions.TrimEntries);

            if (imdbIds.Length == 0)
                return Result<int>.Failure(new Error("400", "Nenhum IMDB ID fornecido"));

            int processedCount = 0;
            int total = imdbIds.Length;
            var errors = new List<string>();

            for (int i = 0; i < imdbIds.Length; i++)
            {
                string rawImdbId = imdbIds[i];
                if (string.IsNullOrWhiteSpace(rawImdbId))
                {
                    if (onProgress != null) await onProgress(new BatchProgressReport(i + 1, total, processedCount));
                    continue;
                }

                if (rawImdbId.Contains('.')) rawImdbId = rawImdbId.Split('.')[0];
                string imdbId = (!rawImdbId.StartsWith("tt", StringComparison.OrdinalIgnoreCase) && long.TryParse(rawImdbId, out _))
                    ? $"tt{rawImdbId}"
                    : rawImdbId;

                string videoUrl = i < videoUrls.Length ? videoUrls[i] : string.Empty;
                string? altVideoUrl = i < altVideoUrls.Length ? altVideoUrls[i] : null;

                int parentalRating = dto.DefaultParentalRating;
                if (i < parentalRatings.Length && !string.IsNullOrWhiteSpace(parentalRatings[i]))
                {
                    if (parentalRatings[i].Equals("L", StringComparison.OrdinalIgnoreCase))
                        parentalRating = 0;
                    else if (int.TryParse(parentalRatings[i], out var parsedRating))
                        parentalRating = parsedRating;
                }

                string? itemError = null;
                var existingMovieResponse = await GetByImdbIdAsync(imdbId);
                Result<GetMovieByImdbResponseDto?>? imdbInfoResult = null;

                if (existingMovieResponse.IsFailure)
                {
                    imdbInfoResult = await _imdbService.GetMovieByImdbIdAsync(imdbId);

                    // Número que não existe no IMDB: tenta como ID do TMDB
                    if (imdbInfoResult.IsFailure && imdbInfoResult.Error.Code == "404" && int.TryParse(rawImdbId, out var tmdbId))
                    {
                        var tmdbInfoResult = await _imdbService.GetMovieByTmdbIdAsync(tmdbId);
                        var resolvedImdbId = tmdbInfoResult.Data?.ImdbId;

                        if (!string.IsNullOrWhiteSpace(resolvedImdbId))
                        {
                            // Link gerado pelo provedor usa o ID antigo
                            videoUrl = videoUrl.Replace($"/{imdbId}.json", $"/{resolvedImdbId}.json");
                            altVideoUrl = altVideoUrl?.Replace($"/{imdbId}.json", $"/{resolvedImdbId}.json");

                            imdbId = resolvedImdbId;
                            imdbInfoResult = tmdbInfoResult;
                            existingMovieResponse = await GetByImdbIdAsync(imdbId);
                        }
                    }
                }

                if (existingMovieResponse.IsSuccess && existingMovieResponse.Data != null)
                {
                    var existingMovie = existingMovieResponse.Data;
                    var updateDto = new UpdateMovieRequestDto
                    {
                        Id = existingMovie.Id,
                        ImdbId = imdbId,
                        Title = existingMovie.Title,
                        Synopsis = existingMovie.Synopsis,
                        Categories = existingMovie.Categories,
                        FranchiseId = existingMovie.FranchiseId,
                        PosterUrl = existingMovie.PosterUrl,
                        BannerUrl = existingMovie.BannerUrl,
                        LogoUrl = existingMovie.LogoUrl,
                        ReleaseYear = existingMovie.ReleaseYear,
                        Review = existingMovie.Review,
                        ParentalRating = parentalRating,
                        VideoUrl = !string.IsNullOrWhiteSpace(videoUrl) ? videoUrl : (existingMovie.Video?.Url ?? string.Empty),
                        AlternativeVideoUrl = !string.IsNullOrWhiteSpace(altVideoUrl) ? altVideoUrl : existingMovie.AlternativeVideoUrl,
                        VideoDuration = existingMovie.Video?.Duration ?? 0,
                        VideoStreamFormat = dto.VideoStreamFormat,
                        VideoSubtitle = existingMovie.Video?.Subtitle,
                        MediaDeliveryProfileId = existingMovie.MediaDeliveryProfileId,
                        MediaRoute = existingMovie.MediaRoute,
                        TrailerVideoYoutubeId = existingMovie.TrailerVideoYoutubeId,
                        HighQuality = dto.HighQuality,
                        FollowRedirect = dto.FollowRedirect,
                        Disabled = existingMovie.Disabled
                    };

                    var updateResult = await UpdateAsync(updateDto);
                    if (updateResult.IsSuccess) processedCount++;
                    else itemError = updateResult.Error.Description;
                }
                else
                {
                    // Sem dados do TMDB não cadastra
                    if (imdbInfoResult?.Data is null)
                    {
                        itemError = $"{imdbId} nao cadastrado: {imdbInfoResult?.Error.Description ?? "sem dados no TMDB"}";
                        errors.Add(itemError);
                        if (onProgress != null) await onProgress(new BatchProgressReport(i + 1, total, processedCount, itemError));
                        continue;
                    }

                    var movieInfo = imdbInfoResult.Data;
                    var createDto = new CreateMovieRequestDto
                    {
                        ImdbId = imdbId,
                        Title = movieInfo.Title,
                        Synopsis = movieInfo.Overview ?? string.Empty,
                        Categories = string.Join(", ", movieInfo.Genres.Select(g => g.Name.ToLower())),
                        PosterUrl = movieInfo.PosterUrl,
                        BannerUrl = movieInfo.BannerUrl,
                        LogoUrl = movieInfo.LogoUrl,
                        ReleaseYear = int.TryParse(movieInfo.ReleaseYear, out var releaseYear) ? releaseYear : 0,
                        Review = movieInfo.VoteAverage,
                        ParentalRating = parentalRating,
                        VideoUrl = videoUrl,
                        AlternativeVideoUrl = altVideoUrl,
                        VideoDuration = movieInfo.DurationInSeconds,
                        VideoStreamFormat = dto.VideoStreamFormat,
                        HighQuality = dto.HighQuality,
                        FollowRedirect = dto.FollowRedirect
                    };

                    var createResult = await CreateAsync(createDto);
                    if (createResult.IsSuccess) processedCount++;
                    else itemError = createResult.Error.Description;
                }

                if (itemError != null) errors.Add(itemError);
                if (onProgress != null) await onProgress(new BatchProgressReport(i + 1, total, processedCount, itemError));
            }

            if (processedCount == 0 && errors.Count > 0)
                return Result<int>.Failure(new Error("400", string.Join(" | ", errors.Take(10))));

            return Result<int>.Success(processedCount);
        }
        catch (Exception ex)
        {
            var error = new Error("500", ex.InnerException?.Message ?? ex.Message);
            return Result<int>.Failure(error);
        }
    }
}
