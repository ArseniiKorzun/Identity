using System.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Cinema.DataAccess.Context;
using Cinema.Domain.Entities;

namespace Cinema.DataAccess.Repositories
{
    public class MovieSessionRepository : IMovieSessionRepository
    {
        private readonly AppDbContext _context;
        private readonly ILogger<MovieSessionRepository> _logger;

        public MovieSessionRepository(AppDbContext context, ILogger<MovieSessionRepository> logger)
        {
            _context = context;
            _logger = logger;
        }

        public Task<List<MovieSession>> GetUpcomingAsync(DateTime now, int? movieId, DateOnly? date, decimal? maxPrice, bool includeUnpublished)
        {
            var query = _context.MovieSessions.Include(s => s.Movie).Where(s => s.StartsAt > now);

            if (!includeUnpublished)
                query = query.Where(s => s.Movie.IsPublished);

            if (movieId is int id)
                query = query.Where(s => s.MovieId == id);

            if (date is DateOnly day)
            {
                var from = day.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
                var to = from.AddDays(1);
                query = query.Where(s => s.StartsAt >= from && s.StartsAt < to);
            }

            if (maxPrice is decimal price)
                query = query.Where(s => s.Price <= price);

            return query.OrderBy(s => s.StartsAt).ToListAsync();
        }

        public async Task<MovieSession> GetByIdAsync(int id)
        {
            var started = Stopwatch.GetTimestamp();
            var session = await _context.MovieSessions.Include(s => s.Movie).FirstOrDefaultAsync(s => s.Id == id);
            var elapsedMs = Stopwatch.GetElapsedTime(started).TotalMilliseconds;

            if (session != null)
                _logger.LogDebug("Operation {Operation} for session {SessionId}: result {Result}, duration {ElapsedMs:F2} ms",
                    "MovieSessionRepository.GetByIdAsync", id, "Found", elapsedMs);
            else
                _logger.LogInformation("Operation {Operation} for session {SessionId}: result {Result}, duration {ElapsedMs:F2} ms",
                    "MovieSessionRepository.GetByIdAsync", id, "NotFound", elapsedMs);

            return session;
        }

        public Task<bool> HasUpcomingForMovieAsync(int movieId, DateTime now) =>
            _context.MovieSessions.AnyAsync(s => s.MovieId == movieId && s.StartsAt > now);

        public void Add(MovieSession session) => _context.MovieSessions.Add(session);

        public void Update(MovieSession session) => _context.MovieSessions.Update(session);

        public void Delete(MovieSession session) => _context.MovieSessions.Remove(session);

        public Task SaveChangesAsync() => _context.SaveChangesAsync();
    }
}
