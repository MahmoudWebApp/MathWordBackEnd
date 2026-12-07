namespace MathWorldAPI.Services;

internal static class ProblemVisualCatalog
{
    private static readonly HashSet<int> Question = new() { 1677, 1748, 1822, 1920, 1987, 2048, 2058, 2097, 2265, 2377, 2549, 2966, 3036, 3075, 3086, 3097, 3100, 3121, 3123, 3128, 3138, 3157, 7212, 7214, 7216, 7223, 7226, 7231, 7236, 7237, 7290, 7310, 7313, 7314, 7315, 7319, 7320, 7323, 7324, 7325, 7331, 7367, 7371, 7394, 7416, 7430, 7440, 7448, 7459, 7471, 7472, 7489, 7519, 7525, 7526, 7530, 7533, 7534, 7540, 7543, 7547, 7558, 7560, 7568, 7582, 7584, 7592 };
    private static readonly HashSet<int> Solution = new() { 764, 1728, 1823, 1824, 1859, 1879, 1880, 1881, 7238, 7352, 7498, 7623 };
    internal static bool Contains(int id, string scope) => scope switch { "question" => Question.Contains(id), "solution" => Solution.Contains(id), _ => false };
}
