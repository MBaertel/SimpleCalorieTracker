namespace ApplicationServices.Utils
{
    /// <summary>A least-squares line through time-stamped values.</summary>
    public sealed record LinearFit(DateTime Origin, double Intercept, double SlopePerDay)
    {
        public double ValueAt(DateTime date) => Intercept + SlopePerDay * (date - Origin).TotalDays;
    }

    public static class Trend
    {
        /// <summary>
        /// Fits a line through the points, or returns null when there are fewer than <paramref name="minPoints"/>
        /// or they span less than <paramref name="minSpanDays"/> days (the trend would be noise).
        /// </summary>
        public static LinearFit? Fit(IEnumerable<(DateTime At, decimal Value)> points, int minPoints = 3, double minSpanDays = 7)
        {
            var list = points.OrderBy(p => p.At).ToList();
            if (list.Count < Math.Max(2, minPoints) || (list[^1].At - list[0].At).TotalDays < minSpanDays) return null;

            var origin = list[0].At;
            var xs = list.Select(p => (p.At - origin).TotalDays).ToList();
            var ys = list.Select(p => (double)p.Value).ToList();
            double meanX = xs.Average(), meanY = ys.Average();
            var sxx = xs.Sum(x => (x - meanX) * (x - meanX));
            if (sxx <= 0) return null;

            var slope = xs.Zip(ys, (x, y) => (x - meanX) * (y - meanY)).Sum() / sxx;
            return new LinearFit(origin, meanY - slope * meanX, slope);
        }
    }
}
