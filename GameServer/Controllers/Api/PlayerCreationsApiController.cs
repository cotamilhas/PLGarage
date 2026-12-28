using System;
using System.Linq;
using System.Collections.Generic;
using GameServer.Implementation.Common;
using GameServer.Models.PlayerData;
using GameServer.Models.PlayerData.PlayerCreations;
using GameServer.Utils;
using GameServer.Models.Request;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GameServer.Controllers.Api
{
    public class PlayerCreationsApiController(Database database) : Controller
    {
        [HttpGet]
        [Route("/api/creationcount")]
        public IActionResult GetCreationCount()
        {
            var q = database.PlayerCreations
                .AsNoTracking()
                .Where(x => x.Type != PlayerCreationType.DELETED 
                && x.Type != PlayerCreationType.STORY
                && x.Type != PlayerCreationType.PLANET
                && x.ModerationStatus != ModerationStatus.BANNED
                && x.ModerationStatus != ModerationStatus.ILLEGAL);

            var total = q.Count();

            var lbpkTypeCounts = q
                .Where(x => !x.IsMNR)
                .GroupBy(x => x.Type)
                .Select(g => new
                {
                    Type = g.Key,
                    Count = g.Count()
                })
                .ToList()
                .ToDictionary(
                    g => g.Type.ToString(),
                    g => g.Count
                );

            var mnrRows = q
                .Where(x => x.IsMNR)
                .GroupBy(x => new { x.Platform, x.Type })
                .Select(g => new
                {
                    g.Key.Platform,
                    g.Key.Type,
                    Count = g.Count()
                })
                .ToList();

            var mnrPlatformCounts = mnrRows
                .GroupBy(x => x.Platform)
                .ToDictionary(
                    g => g.Key.ToString(),
                    g => g.ToDictionary(
                        x => x.Type.ToString(),
                        x => x.Count
                    )
                );

            var lbpkTotal = q.Count(x => !x.IsMNR);
            var mnrPS3Total = q.Count(x => x.IsMNR && x.Platform == Platform.PS3);
            var mnrPSPTotal = q.Count(x => x.IsMNR && x.Platform == Platform.PSP);
            var mnrPSVTotal = q.Count(x => x.IsMNR && x.Platform == Platform.PSV);

            return Json(new
            {
                total,
                totalLBPK = lbpkTotal,
                totalMNRPS3 = mnrPS3Total,
                totalMNRPSP = mnrPSPTotal,
                totalMNRPSV = mnrPSVTotal,
                lbpk = lbpkTypeCounts,
                mnr = mnrPlatformCounts
            });
        }

        [HttpGet]
        [Route("/api/creation")]
        public IActionResult GetCreationById(int id)
        {
            var creation = database.PlayerCreations
                .AsNoTracking()
                .Where(x => x.PlayerCreationId == id
                && x.Type != PlayerCreationType.DELETED
                && x.Type != PlayerCreationType.STORY)
                .Select(x => new
                {
                    x.PlayerCreationId,
                    x.Name,
                    x.Description,
                    rating = x.StarRating,
                    x.Hearts,
                    x.Author.UserId,
                    x.Author.Username,
                    type = x.Type.ToString(),
                    x.Tags,
                    x.Platform,
                    x.IsMNR,
                    ModerationStatus = x.ModerationStatus == 0 ? "APPROVED" : x.ModerationStatus.ToString(),
                    x.IsRemixable,
                    autoReset = x.Type == PlayerCreationType.TRACK ? x.AutoReset : (bool?)null,
                    x.CreatedAt,
                    pointsAllTime = x.Points,
                    pointsThisWeek = x.PointsThisWeek,
                    pointsLastWeek = x.PointsLastWeek,
                    downloadsAllTime = x.Downloads,
                    downloadsThisWeek = x.DownloadsThisWeek,
                    downloadsLastWeek = x.DownloadsLastWeek,
                    viewsAllTime = x.Views,
                    viewsThisWeek = x.ViewsThisWeek,
                    viewsLastWeek = x.ViewsLastWeek,
                    recordBestLapTime = x.Type == PlayerCreationType.TRACK && x.IsMNR
                        ? x.Scores.Where(s => s.SubGroupId == 703).OrderBy(s => s.BestLapTime).Select(s => (float?)s.BestLapTime).FirstOrDefault()
                        : null,
                    recordScore = x.Type == PlayerCreationType.TRACK && !x.IsMNR
                        ? x.Scores.Max(s => (float?)s.Points)
                        : null,
                    recordFinishTime = x.Type == PlayerCreationType.TRACK && !x.IsMNR
                        ? x.Scores.Max(s => (float?)s.FinishTime)
                        : null,
                    recordLongestDrift = x.LongestDrift,
                    recordLongestHangTime = x.LongestHangTime
                })
                .FirstOrDefault();

            if (creation == null)
                return NotFound(new { error = "error_creation_not_found"});

            return Json(creation);
        }

        [HttpGet]
        [Route("/api/creations")]
        public IActionResult GetCreations(
            string username = null,
            string query = null,
            PlayerCreationType? type = null,
            Platform? platform = null,
            bool? isRemixable = null,
            bool? autoReset = null,
            bool? isMnr = null,
            int page = 1, int perPage = 10, SortOrder? sortOrder = null)
        {
            page = Math.Max(page, 1);
            if (perPage < 1 || perPage > 10) perPage = 10;

            var q = database.PlayerCreations
                .AsNoTracking()
                .Where(x =>
                    (x.Type == PlayerCreationType.CHARACTER
                    || x.Type == PlayerCreationType.KART
                    || x.Type == PlayerCreationType.TRACK)
                    && x.ModerationStatus != ModerationStatus.BANNED
                    && x.ModerationStatus != ModerationStatus.ILLEGAL);

            if (!string.IsNullOrEmpty(username))
                q = q.Where(x => x.Author.Username == username);

            if (!string.IsNullOrEmpty(query))
                q = q.Where(x => x.Name.Contains(query) || x.Description.Contains(query));

            if (type.HasValue) q = q.Where(x => x.Type == type.Value);
            if (platform.HasValue) q = q.Where(x => x.Platform == platform.Value);
            if (isMnr.HasValue) q = q.Where(x => x.IsMNR == isMnr.Value);
            if (isRemixable.HasValue) q = q.Where(x => x.IsRemixable == isRemixable.Value);
            if (autoReset.HasValue)
                q = q.Where(x => x.Type == PlayerCreationType.TRACK && x.AutoReset == autoReset.Value);

            var total = q.Count();

            var ordered = sortOrder == SortOrder.asc
                ? q.OrderBy(x => x.CreatedAt).ThenBy(x => x.PlayerCreationId)
                : q.OrderByDescending(x => x.CreatedAt).ThenByDescending(x => x.PlayerCreationId);

            var creations = ordered
                .Skip((page - 1) * perPage)
                .Take(perPage)
                .Select(x => new
                {
                    x.PlayerCreationId,
                    x.Name,
                    x.Description,
                    rating = x.StarRating,
                    x.Hearts,
                    x.Author.UserId,
                    x.Author.Username,
                    type = x.Type.ToString(),
                    x.Tags,
                    x.Platform,
                    x.IsMNR,
                    x.IsRemixable,
                    autoReset = x.Type == PlayerCreationType.TRACK ? x.AutoReset : (bool?)null,
                    x.CreatedAt,
                    pointsAllTime = x.PointsData.Sum(p => p.Amount),
                    pointsThisWeek = x.PointsData.Where(p => p.CreatedAt >= TimeUtils.ThisWeekStart).Sum(p => p.Amount),
                    pointsLastWeek = x.PointsData.Where(p => p.CreatedAt >= TimeUtils.LastWeekStart && p.CreatedAt < TimeUtils.ThisWeekStart).Sum(p => p.Amount),
                    downloadsAllTime = x.DownloadsData.Count,
                    downloadsThisWeek = x.DownloadsData.Count(d => d.DownloadedAt >= TimeUtils.ThisWeekStart),
                    downloadsLastWeek = x.DownloadsData.Count(d => d.DownloadedAt >= TimeUtils.LastWeekStart && d.DownloadedAt < TimeUtils.ThisWeekStart),
                    viewsAllTime = x.ViewsData.Count,
                    viewsThisWeek = x.ViewsData.Count(v => v.ViewedAt >= TimeUtils.ThisWeekStart),
                    viewsLastWeek = x.ViewsData.Count(v => v.ViewedAt >= TimeUtils.LastWeekStart && v.ViewedAt < TimeUtils.ThisWeekStart),
                    recordBestLapTime = x.Type == PlayerCreationType.TRACK && x.IsMNR
                        ? x.Scores.Where(s => s.SubGroupId == 703).OrderBy(s => s.BestLapTime).Select(s => (float?)s.BestLapTime).FirstOrDefault()
                        : null,
                    recordScore = x.Type == PlayerCreationType.TRACK && !x.IsMNR
                        ? x.Scores.Max(s => (float?)s.Points)
                        : null,
                    recordFinishTime = x.Type == PlayerCreationType.TRACK && !x.IsMNR
                        ? x.Scores.Max(s => (float?)s.FinishTime)
                        : null,
                    recordLongestDrift = x.LongestDrift,
                    recordLongestHangTime = x.LongestHangTime
                })
                .ToList();

            if (creations.Count == 0)
                return NotFound(new
                {
                    error = string.IsNullOrEmpty(username)
                        ? "error_creation_not_found"
                        : "error_player_not_found"
                });

            return Json(new { total, creations });
        }

        [HttpGet]
        [Route("/api/creation/{id}/comments")]
        public IActionResult GetCreationComments(int id, int page = 1, int perPage = 10, SortOrder? sortOrder = null)
        {
            if (page < 1) page = 1;
            if (perPage < 1) perPage = 10;
            if (perPage > 10) perPage = 10;

            var creation = database.PlayerCreations
                .AsNoTracking()
                .Where(x => x.PlayerCreationId == id)
                .Select(x => new { x.IsMNR })
                .FirstOrDefault();

            if (creation == null)
                return NotFound(new { error = "error_creation_not_found" });

            if (creation.IsMNR)
            {
                var baseQuery = database.PlayerCreationRatings
                    .AsNoTracking()
                    .Where(x => x.PlayerCreationId == id && x.Comment != null && x.Comment != "");

                var total = baseQuery.Count();
                var orderedQuery = ((sortOrder ?? SortOrder.desc) == SortOrder.asc)
                    ? baseQuery.OrderBy(x => x.RatedAt)
                    : baseQuery.OrderByDescending(x => x.RatedAt);

                var comments = orderedQuery
                    .Skip((page - 1) * perPage)
                    .Take(perPage)
                    .Select(x => new
                    {
                        x.Id,
                        x.Comment,
                        CreatedAt = x.RatedAt,
                        x.Player.Username
                    })
                    .ToList();

                return Json(new { total, comments });
            }
            else
            {
                var baseQuery = database.PlayerCreationComments
                    .AsNoTracking()
                    .Where(x => x.PlayerCreationId == id);

                var total = baseQuery.Count();
                var orderedQuery = ((sortOrder ?? SortOrder.desc) == SortOrder.asc)
                    ? baseQuery.OrderBy(x => x.CreatedAt)
                    : baseQuery.OrderByDescending(x => x.CreatedAt);

                var comments = orderedQuery
                    .Skip((page - 1) * perPage)
                    .Take(perPage)
                    .Select(x => new
                    {
                        x.Id,
                        comment = x.Body,
                        x.CreatedAt,
                        x.Player.UserId,
                        x.Player.Username
                    })
                    .ToList();

                return Json(new { total, comments });
            }
        }

        [HttpGet]
        [Route("/api/topmods")]
        public IActionResult GetTopMods([FromQuery] Platform platform = Platform.PS3)
        {
            return TopCreations(PlayerCreationType.CHARACTER, platform);
        }

        [HttpGet]
        [Route("/api/topkarts")]
        public IActionResult GetTopKarts([FromQuery] Platform platform = Platform.PS3)
        {
            return TopCreations(PlayerCreationType.KART, platform);
        }

        [HttpGet]
        [Route("/api/toptracks")]
        public IActionResult GetTopTracks([FromQuery] Platform platform = Platform.PS3)
        {
            return TopCreations(PlayerCreationType.TRACK, platform);
        }

        [HttpGet]
        [Route("/api/most_hearted")]
        public IActionResult GetMostHeartedTracks([FromQuery] Platform platform = Platform.PS3, SortOrder? sortOrder = null)
        {
            var query = database.PlayerCreations
                .AsNoTracking()
                .Where(x => x.Platform == platform
                    && !x.IsMNR
                    && x.Type == PlayerCreationType.TRACK
                    && x.ModerationStatus != ModerationStatus.BANNED
                    && x.ModerationStatus != ModerationStatus.ILLEGAL);

            var orderedQuery = ((sortOrder ?? SortOrder.desc) == SortOrder.asc)
                ? query.OrderBy(x => x.Hearts).ThenBy(x => x.CreatedAt)
                : query.OrderByDescending(x => x.Hearts).ThenByDescending(x => x.CreatedAt);

            var total = orderedQuery.Count();

            var creations = orderedQuery
                .Take(5)
                .Select(x => new
                {
                    id = x.PlayerCreationId,
                    x.Name,
                    x.Description,
                    type = x.Type.ToString(),
                    creatorUserId = x.Author.UserId,
                    creatorUsername = x.Author.Username,
                    platform = x.Platform.ToString(),
                    x.Tags,
                    x.CreatedAt,
                    x.UpdatedAt,
                    hearts = x.Hearts,
                    rating = x.RatingUp,
                    racesStarted = x.RacesStarted,
                    recordScore = x.Scores.Max(s => (float?)s.Points),
                    recordFinishTime = x.Scores.Max(s => (float?)s.FinishTime),
                })
                .ToList();

            return Json(creations);
        }

        [HttpGet]
        [Route("/api/team_picks")]
        public IActionResult GetTeamPicks(int page = 1, int perPage = 10, SortOrder? sortOrder = null)
        {
            var query = database.PlayerCreations
                .AsNoTracking()
                .Where(x => x.IsTeamPick
                    && x.Type == PlayerCreationType.TRACK
                    && x.ModerationStatus != ModerationStatus.BANNED
                    && x.ModerationStatus != ModerationStatus.ILLEGAL);

            var orderedQuery = ((sortOrder ?? SortOrder.desc) == SortOrder.asc)
                ? query.OrderBy(x => x.UpdatedAt)
                : query.OrderByDescending(x => x.UpdatedAt);

            var total = orderedQuery.Count();

            var creations = orderedQuery
                .Skip((page - 1) * perPage)
                .Take(perPage)
                .Select(x => new
                {
                    id = x.PlayerCreationId,
                    x.Name,
                    x.Description,
                    Type = x.Type.ToString(),
                    creatorUserId = x.Author.UserId,
                    creatorUsername = x.Author.Username,
                    platform = x.Platform.ToString(),
                    isMnr = x.IsMNR,
                    x.Tags,
                    x.CreatedAt,
                    x.UpdatedAt,
                    hearts = x.Hearts,
                })
                .ToList();

            return Json(new
            {
                total,
                creations
            });
        }

        [HttpGet]
        [Route("/api/ranked_pool")]
        public IActionResult GetRankedPool(bool weekend = false, int page = 1, int perPage = 10)
        {
            if (page <= 0)
                page = 1;
            if (perPage <= 0)
                perPage = 10;

            var pool = ContentUpdates.ReadRankedPoolData();

            if (pool == null)
                return NotFound(new { error = "error_no_ranked_pool_file" });

            var list = pool.GetList(weekend);
            var pageIds = list
                .Skip(PageCalculator.GetPageStart(page, perPage))
                .Take(perPage)
                .ToList();

            var infos = database.PlayerCreations
                .AsNoTracking()
                .Where(x => pageIds.Contains(x.PlayerCreationId))
                .Select(x => new
                {
                    id = x.PlayerCreationId,
                    name = x.Name,
                    creatorUserId = x.PlayerId,
                    username = x.Author.Username,
                    x.StarRating
                })
                .ToList()
                .ToDictionary(info => info.id);

            var entries = pageIds
                .Select(id => infos[id])
                .ToList();

            return Json(new
            {
                total = list.Count,
                page = entries,
                weekendActive = pool.IsWeekendActive(DateTime.UtcNow)
            });
        }

        private IActionResult TopCreations(
            PlayerCreationType playerCreationType,
            Platform platform)
        {
            var query = database.PlayerCreations
                .AsNoTracking()
                .Where(x => x.Platform == platform
                    && x.IsMNR
                    && x.Type == playerCreationType
                    && x.Type != PlayerCreationType.DELETED
                    && x.Type != PlayerCreationType.STORY
                    && x.ModerationStatus != ModerationStatus.BANNED
                    && x.ModerationStatus != ModerationStatus.ILLEGAL);

            var total = query.Count();
            List<int> topTrackIds = null;
            if (playerCreationType == PlayerCreationType.TRACK)
            {
                var today = TimeUtils.DayStart;
                var yesterday = TimeUtils.YesterdayStart;
                var hotLapTracks = new HashSet<int>();
                var hotlap = ContentUpdates.ReadHotlapData();
                if (hotlap != null)
                {
                    hotLapTracks.Add(hotlap.TrackId);
                    foreach (var past in hotlap.History ?? [])
                        if (past.EndedAt >= yesterday.AddMinutes(5))
                            hotLapTracks.Add(past.TrackId);
                }

                var racesYesterday = database.PlayerCreationRacesStarted
                    .Where(race => race.StartedAt >= yesterday && race.StartedAt < today)
                    .GroupBy(race => race.PlayerCreationId)
                    .Select(group => new { Id = group.Key, Races = group.Count() })
                    .ToDictionary(entry => entry.Id, entry => entry.Races);
                var racedIds = racesYesterday.Keys.Where(id => !hotLapTracks.Contains(id)).ToList();

                topTrackIds = query
                    .Where(match => racedIds.Contains(match.PlayerCreationId))
                    .ToList()
                    .OrderByDescending(match => racesYesterday[match.PlayerCreationId])
                    .ThenByDescending(match => match.Downloads)
                    .ThenBy(match => match.PlayerCreationId)
                    .Take(5)
                    .Select(match => match.PlayerCreationId)
                    .ToList();
                query = query.Where(x => topTrackIds.Contains(x.PlayerCreationId));
            }
            else
            {
                query = query.OrderByDescending(x => x.PointsYesterday)
                    .ThenByDescending(x => x.Downloads)
                    .ThenBy(x => x.PlayerCreationId);
            }

            var creations = query
                .Take(5)
                .Select(x => new
                {
                    id = x.PlayerCreationId,
                    x.Name,
                    x.Description,
                    rating = x.StarRating,
                    type = x.Type.ToString(),
                    creatorUserId = x.Author.UserId,
                    creatorUsername = x.Author.Username,
                    platform = x.Platform.ToString(),
                    isMnr = x.IsMNR,
                    x.IsRemixable,
                    autoReset = x.Type == PlayerCreationType.TRACK ? x.AutoReset : (bool?)null,
                    x.Tags,
                    x.CreatedAt,
                    x.UpdatedAt,
                    pointsYesterday = x.PointsYesterday,
                    points = x.Points,
                    pointsThisWeek = x.PointsThisWeek,
                    pointsLastWeek = x.PointsLastWeek,
                    downloads = x.Downloads,
                    downloadsThisWeek = x.DownloadsThisWeek,
                    downloadsLastWeek = x.DownloadsLastWeek,
                    views = x.Views,
                    viewsThisWeek = x.ViewsThisWeek,
                    viewsLastWeek = x.ViewsLastWeek,
                    hearts = x.Hearts,
                    racesStarted = x.RacesStarted,
                    longestDrift = x.LongestDrift,
                    longestHangTime = x.LongestHangTime,
                    recordBestLapTime = x.Type == PlayerCreationType.TRACK && x.IsMNR
                        ? x.Scores.Where(s => s.SubGroupId == 703).OrderBy(s => s.BestLapTime).Select(s => (float?)s.BestLapTime).FirstOrDefault()
                        : null,
                    recordScore = x.Type == PlayerCreationType.TRACK && !x.IsMNR
                        ? x.Scores.Max(s => (float?)s.Points)
                        : null,
                    recordFinishTime = x.Type == PlayerCreationType.TRACK && !x.IsMNR
                        ? x.Scores.Max(s => (float?)s.FinishTime)
                        : null
                })
                .ToList();

            if (topTrackIds != null)
                creations = creations.OrderBy(x => topTrackIds.IndexOf(x.id)).ToList();

            return Json(creations);
        }

        protected override void Dispose(bool disposing)
        {
            database.Dispose();
            base.Dispose(disposing);
        }
    }
}