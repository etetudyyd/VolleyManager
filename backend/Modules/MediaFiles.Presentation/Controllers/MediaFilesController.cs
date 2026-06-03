using Microsoft.AspNetCore.Authorization;
using MediaFiles.Application.Features.Commands.AbortMultipartUpload;
using MediaFiles.Application.Features.Commands.CancelMultipartUpload;
using MediaFiles.Application.Features.Commands.CompleteMultipartUpload;
using MediaFiles.Application.Features.Commands.Delete;
using MediaFiles.Application.Features.Commands.DeleteAvatar;
using MediaFiles.Application.Features.Commands.GenerateUploadUrl;
using MediaFiles.Application.Features.Commands.GetChunkUploadUrl;
using MediaFiles.Application.Features.Commands.StartMultipartUpload;
using MediaFiles.Application.Features.Commands.Upload;
using MediaFiles.Application.Features.Commands.UploadAvatar;
using MediaFiles.Application.Features.Queries.Download;
using MediaFiles.Application.Features.Queries.GetCurrentAvatar;
using MediaFiles.Application.Features.Queries.GetDownloadUrl;
using MediaFiles.Application.Features.Queries.GetDownloadUrls;
using MediaFiles.Application.Features.Queries.GetMediaAssetInfo;
using MediaFiles.Application.Features.Queries.GetMediaAssetsInfo;

namespace MediaFiles.Presentation.Controllers;

[ApiController]
[Route("api/files")]
public sealed class MediaFilesController : ControllerBase
{
    [HttpGet("avatars/users/{userId:guid}")]
    [ProducesResponseType(typeof(Envelope<MediaAssetInfoDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(Envelope), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetUserAvatar(
        Guid userId,
        [FromServices] GetCurrentAvatarHandler handler,
        CancellationToken cancellationToken)
    {
        Result<MediaAssetInfoDto?, Error> result = await handler.Handle(
            new GetCurrentAvatarQuery("user", userId),
            cancellationToken);

        return ToActionResult(result);
    }

    [HttpPost("avatars/users/{userId:guid}")]
    [ProducesResponseType(typeof(Envelope<Guid>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(Envelope), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> UploadUserAvatar(
        Guid userId,
        [FromForm] UploadAvatarRequest request,
        [FromServices] UploadUserAvatarHandler handler,
        CancellationToken cancellationToken)
    {
        Result<Guid, Error> result = await handler.Handle(
            new UploadUserAvatarCommand(userId, request.FormFile),
            cancellationToken);

        return ToActionResult(result);
    }

    [HttpDelete("avatars/users/{userId:guid}")]
    [ProducesResponseType(typeof(Envelope), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(Envelope), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteUserAvatar(
        Guid userId,
        [FromServices] DeleteAvatarHandler handler,
        CancellationToken cancellationToken)
    {
        UnitResult<Error> result = await handler.Handle(
            new DeleteAvatarCommand("user", userId),
            cancellationToken);

        return ToActionResult(result);
    }

    [HttpGet("avatars/tournaments/{tournamentId:guid}")]
    [ProducesResponseType(typeof(Envelope<MediaAssetInfoDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(Envelope), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetTournamentAvatar(
        Guid tournamentId,
        [FromServices] GetCurrentAvatarHandler handler,
        CancellationToken cancellationToken)
    {
        Result<MediaAssetInfoDto?, Error> result = await handler.Handle(
            new GetCurrentAvatarQuery("tournament", tournamentId),
            cancellationToken);

        return ToActionResult(result);
    }

    [HttpPost("avatars/tournaments/{tournamentId:guid}")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(Envelope<Guid>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(Envelope), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> UploadTournamentAvatar(
        Guid tournamentId,
        [FromForm] UploadAvatarRequest request,
        [FromServices] UploadTournamentAvatarHandler handler,
        CancellationToken cancellationToken)
    {
        Result<Guid, Error> result = await handler.Handle(
            new UploadTournamentAvatarCommand(tournamentId, request.FormFile),
            cancellationToken);

        return ToActionResult(result);
    }

    [HttpDelete("avatars/tournaments/{tournamentId:guid}")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(Envelope), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(Envelope), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteTournamentAvatar(
        Guid tournamentId,
        [FromServices] DeleteAvatarHandler handler,
        CancellationToken cancellationToken)
    {
        UnitResult<Error> result = await handler.Handle(
            new DeleteAvatarCommand("tournament", tournamentId),
            cancellationToken);

        return ToActionResult(result);
    }

    [HttpPost("upload")]
    [ProducesResponseType(typeof(Envelope<Guid>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(Envelope), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Upload(
        [FromForm] UploadFileRequest request,
        [FromServices] UploadFileHandler handler,
        CancellationToken cancellationToken)
    {
        Result<Guid, Error> result = await handler.Handle(new UploadFileCommand(request), cancellationToken);

        return ToActionResult(result);
    }

    [HttpPut("upload/url/{id:guid}")]
    [ProducesResponseType(typeof(Envelope<string>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(Envelope), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GenerateUploadUrl(
        Guid id,
        [FromServices] GenerateUploadUrlHandler handler,
        CancellationToken cancellationToken)
    {
        Result<string, Error> result = await handler.Handle(new GenerateUploadUrlCommand(id), cancellationToken);

        return ToActionResult(result);
    }

    [HttpGet("download/{id:guid}")]
    [ProducesResponseType(typeof(Envelope<string>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(Envelope), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Download(
        Guid id,
        [FromServices] DownloadFileHandler handler,
        CancellationToken cancellationToken)
    {
        Result<string, Error> result = await handler.Handle(new DownloadFileQuery(id), cancellationToken);

        return ToActionResult(result);
    }

    [HttpGet("download/url/{*path}")]
    [ProducesResponseType(typeof(Envelope<string>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(Envelope), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetDownloadUrl(
        string path,
        [FromServices] GetDownloadUrlHandler handler,
        CancellationToken cancellationToken)
    {
        Result<string, Error> result = await handler.Handle(new GetDownloadUrlQuery(path), cancellationToken);

        return ToActionResult(result);
    }

    [HttpGet("download/urls")]
    [ProducesResponseType(typeof(Envelope<IReadOnlyList<string>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(Envelope), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetDownloadUrls(
        [FromQuery] string[] paths,
        [FromServices] GetDownloadUrlsHandler handler,
        CancellationToken cancellationToken)
    {
        Result<IReadOnlyList<string>, Error> result = await handler.Handle(new GetDownloadUrlsQuery(paths), cancellationToken);

        return ToActionResult(result);
    }

    [HttpGet("{mediaAssetId:guid}")]
    [ProducesResponseType(typeof(Envelope<MediaAssetInfoDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetInfo(
        Guid mediaAssetId,
        [FromServices] GetMediaAssetInfoHandler handler,
        CancellationToken cancellationToken)
    {
        Result<MediaAssetInfoDto?, Error> result = await handler.Handle(
            new GetMediaAssetInfoHandlerQuery(mediaAssetId),
            cancellationToken);

        return ToActionResult(result);
    }

    [HttpPost("batch")]
    [ProducesResponseType(typeof(Envelope<GetMediaAssetsInfoResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetBatchInfo(
        [FromBody] GetMediaAssetsInfoRequest request,
        [FromServices] GetMediaAssetsInfoHandler handler,
        CancellationToken cancellationToken)
    {
        Result<GetMediaAssetsInfoResponse, Error> result = await handler.Handle(
            new GetMediaAssetsInfoHandlerQuery(request),
            cancellationToken);

        return ToActionResult(result);
    }

    [HttpPost("multipart/start")]
    [ProducesResponseType(typeof(Envelope<StartMultipartUploadFileResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(Envelope), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> StartMultipartUpload(
        [FromBody] StartMultipartUploadFileRequest request,
        [FromServices] StartMultipartUploadFileHandler handler,
        CancellationToken cancellationToken)
    {
        Result<StartMultipartUploadFileResponse, Error> result = await handler.Handle(
            new StartMultipartUploadFileCommand(request),
            cancellationToken);

        return ToActionResult(result);
    }

    [HttpPost("multipart/url")]
    [ProducesResponseType(typeof(Envelope<GetChunkUploadUrlFileResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(Envelope), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetChunkUploadUrl(
        [FromBody] GetChunkUploadUrlFileRequest request,
        [FromServices] GetChunkUploadUrlFileHandler handler,
        CancellationToken cancellationToken)
    {
        Result<GetChunkUploadUrlFileResponse, Error> result = await handler.Handle(
            new GetChunkUploadUrlFileCommand(request),
            cancellationToken);

        return ToActionResult(result);
    }

    [HttpPost("multipart/complete")]
    [ProducesResponseType(typeof(Envelope), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(Envelope), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CompleteMultipartUpload(
        [FromBody] CompleteMultipartUploadFileRequest request,
        [FromServices] CompleteMultipartUploadFileHandler handler,
        CancellationToken cancellationToken)
    {
        UnitResult<Error> result = await handler.Handle(new CompleteMultipartUploadFileCommand(request), cancellationToken);

        return ToActionResult(result);
    }

    [HttpPost("multipart/abort")]
    [ProducesResponseType(typeof(Envelope), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(Envelope), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> AbortMultipartUpload(
        [FromBody] AbortMultipartUploadFileRequest request,
        [FromServices] AbortMultipartUploadFileHandler handler,
        CancellationToken cancellationToken)
    {
        UnitResult<Error> result = await handler.Handle(new AbortMultipartUploadFileCommand(request), cancellationToken);

        return ToActionResult(result);
    }

    [HttpPost("multipart/cancel")]
    [ProducesResponseType(typeof(Envelope), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(Envelope), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CancelMultipartUpload(
        [FromBody] CancelMultipartUploadFileRequest request,
        [FromServices] CancelMultipartUploadFileHandler handler,
        CancellationToken cancellationToken)
    {
        UnitResult<Error> result = await handler.Handle(new CancelMultipartUploadFileCommand(request), cancellationToken);

        return ToActionResult(result);
    }

    [HttpDelete("delete/{id:guid}")]
    [ProducesResponseType(typeof(Envelope<Guid>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(Envelope), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(
        Guid id,
        [FromServices] DeleteFileHandler handler,
        CancellationToken cancellationToken)
    {
        Result<Guid, Error> result = await handler.Handle(new DeleteFileCommand(id), cancellationToken);

        return ToActionResult(result);
    }

    private IActionResult ToActionResult<TValue>(Result<TValue, Error> result)
    {
        return result.IsSuccess
            ? Ok(Envelope<TValue>.Ok(result.Value))
            : Error(result.Error);
    }

    private IActionResult ToActionResult(UnitResult<Error> result)
    {
        return result.IsSuccess
            ? Ok(Envelope.Ok())
            : Error(result.Error);
    }

    private ObjectResult Error(Error error) => StatusCode(GetStatusCode(error.Type), Envelope.Fail(error));

    private static int GetStatusCode(ErrorType errorType) =>
        errorType switch
        {
            ErrorType.VALIDATION => StatusCodes.Status400BadRequest,
            ErrorType.NOT_FOUND => StatusCodes.Status404NotFound,
            ErrorType.CONFLICT => StatusCodes.Status409Conflict,
            ErrorType.FAILURE => StatusCodes.Status500InternalServerError,
            ErrorType.AUTHENTICATION => StatusCodes.Status401Unauthorized,
            ErrorType.AUTHORIZATION => StatusCodes.Status403Forbidden,
            _ => StatusCodes.Status500InternalServerError,
        };
}
