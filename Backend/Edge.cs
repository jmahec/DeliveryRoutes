namespace Backend;

/// <summary>A directed edge that points to a vertex with a given weight (meters).</summary>
public readonly record struct Edge<T>(T To, double Weight) where T : notnull;
