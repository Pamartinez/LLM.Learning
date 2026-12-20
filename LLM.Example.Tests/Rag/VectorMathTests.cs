using LLM.Example.Rag;

namespace LLM.Example.Tests.Rag;

public class VectorMathTests
{
    [Fact]
    public void Identical_vectors_score_one() =>
        Assert.Equal(1f, VectorMath.CosineSimilarity([1, 2, 3], [1, 2, 3]), 5);

    [Fact]
    public void Direction_matters_not_length() =>
        Assert.Equal(1f, VectorMath.CosineSimilarity([1, 2, 3], [10, 20, 30]), 5);

    [Fact]
    public void Perpendicular_vectors_score_zero() =>
        Assert.Equal(0f, VectorMath.CosineSimilarity([1, 0], [0, 1]), 5);

    [Fact]
    public void Opposite_vectors_score_minus_one() =>
        Assert.Equal(-1f, VectorMath.CosineSimilarity([1, 2], [-1, -2]), 5);

    [Fact]
    public void A_zero_vector_scores_zero_instead_of_dividing_by_zero() =>
        Assert.Equal(0f, VectorMath.CosineSimilarity([0, 0], [1, 2]));

    [Fact]
    public void Different_lengths_are_rejected() =>
        Assert.Throws<ArgumentException>(() => VectorMath.CosineSimilarity([1, 2], [1, 2, 3]));
}
