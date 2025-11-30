class Program
{
    static void Main()
    {
        var payoffMatrix = GetPayoffMatrix();
        var stateProbabilities = GetProbabilities();

        var numberOfAlternatives = payoffMatrix.GetLength(0);

        // Using formula: min_j f_ij
        var minimumPayoffsPerAlternative = ComputeMinimumPayoffsPerAlternative(payoffMatrix);

        // Using formula: B_i = Σ p_j * f_ij
        var expectedPayoffsPerAlternative = ComputeExpectedPayoffsPerAlternative(payoffMatrix, stateProbabilities);

        PrintBasicPayoffTable(minimumPayoffsPerAlternative, expectedPayoffsPerAlternative);

        // Hodges–Lehmann formula:
        // HL_i(lambda) = expectedPayoff + lambda * (minPayoff - expectedPayoff)
        Func<int, double, double> hodgesLehmannFunction = (alternativeIndex, lambda) =>
        {
            return expectedPayoffsPerAlternative[alternativeIndex] +
                   lambda * (minimumPayoffsPerAlternative[alternativeIndex] -
                             expectedPayoffsPerAlternative[alternativeIndex]);
        };

        // Intersection points for lambda
        var intersectionPoints = FindHodgesLehmannIntersections(minimumPayoffsPerAlternative, expectedPayoffsPerAlternative);

        PrintIntersectionPoints(intersectionPoints);

        var optimalAlternatives = AnalyzeHodgesLehmannIntervals(intersectionPoints, numberOfAlternatives, hodgesLehmannFunction);

        PrintHodgesLehmannCheck(minimumPayoffsPerAlternative, expectedPayoffsPerAlternative, hodgesLehmannFunction);
        PrintFinalOptimalResult(optimalAlternatives);
    }

    static double[,] GetPayoffMatrix() => new double[,]
        {
            {45, 32, 16},
            {15,  8, 10},
            {20, 18, 14},
            {30, 23,  7}
        };

    static double[] GetProbabilities()
    {
        double lowProbability = 0.1;     
        double mediumProbability = 0.5;  
        double highProbability = 0.4;

        return [highProbability, mediumProbability, lowProbability];
    }

    // Minimum payoff per alternative
    static double[] ComputeMinimumPayoffsPerAlternative(double[,] payoffMatrix)
    {
        var numberOfAlternatives = payoffMatrix.GetLength(0);
        var numberOfStates = payoffMatrix.GetLength(1);

        return Enumerable.Range(0, numberOfAlternatives)
                         .Select(alternativeIndex =>
                         {
                             return Enumerable.Range(0, numberOfStates)
                                              .Select(stateIndex => payoffMatrix[alternativeIndex, stateIndex])
                                              .Min();
                         })
                         .ToArray();
    }

    // Expected payoff per alternative: B_i = Σ p_j * f_ij
    static double[] ComputeExpectedPayoffsPerAlternative(double[,] payoffMatrix, double[] stateProbabilities)
    {
        var numberOfAlternatives = payoffMatrix.GetLength(0);
        var numberOfStates = payoffMatrix.GetLength(1);
        var expectedPayoffs = new double[numberOfAlternatives];

        for (var alternativeIndex = 0; alternativeIndex < numberOfAlternatives; alternativeIndex++)
        {
            var sum = 0.0;

            for (var stateIndex = 0; stateIndex < numberOfStates; stateIndex++)
            {
                sum += stateProbabilities[stateIndex] * payoffMatrix[alternativeIndex, stateIndex];
            }

            expectedPayoffs[alternativeIndex] = sum;
        }

        return expectedPayoffs;
    }

    // Find intersections of HL_i(lambda) and HL_j(lambda)
    static List<double> FindHodgesLehmannIntersections(double[] minimumPayoffs, double[] expectedPayoffs)
    {
        var numberOfAlternatives = minimumPayoffs.Length;
        var intersections = new List<double>();

        for (var alternativeAIndex = 0; alternativeAIndex < numberOfAlternatives; alternativeAIndex++)
        {
            for (var alternativeBIndex = alternativeAIndex + 1; alternativeBIndex < numberOfAlternatives; alternativeBIndex++)
            {
                var numerator = expectedPayoffs[alternativeBIndex] - expectedPayoffs[alternativeAIndex];
                var denominator = (minimumPayoffs[alternativeAIndex] - expectedPayoffs[alternativeAIndex]) -
                                  (minimumPayoffs[alternativeBIndex] - expectedPayoffs[alternativeBIndex]);

                if (Math.Abs(denominator) < 1e-12)
                {
                    continue;
                }

                var lambda = numerator / denominator;

                if (lambda >= 0 && lambda <= 1)
                {
                    intersections.Add(lambda);
                }
            }
        }

        intersections.Add(0);
        intersections.Add(1);

        return intersections.Distinct().OrderBy(x => x).ToList();
    }

    // Analyze HL(lambda) intervals and determine optimal alternatives
    static HashSet<int> AnalyzeHodgesLehmannIntervals(List<double> lambdaPoints, int numberOfAlternatives,
        Func<int, double, double> hodgesLehmannFunction)
    {
        var winners = new HashSet<int>();

        Console.WriteLine("Intervals on [0,1] and optimal alternatives:");

        for (var intervalIndex = 0; intervalIndex < lambdaPoints.Count - 1; intervalIndex++)
        {
            var lambdaStart = lambdaPoints[intervalIndex];
            var lambdaEnd = lambdaPoints[intervalIndex + 1];
            var lambdaMid = (lambdaStart + lambdaEnd) / 2.0;

            var bestAlternativeIndex = Enumerable.Range(0, numberOfAlternatives)
                                                 .OrderByDescending(index => hodgesLehmannFunction(index, lambdaMid))
                                                 .First();

            var bestValue = hodgesLehmannFunction(bestAlternativeIndex, lambdaMid);

            winners.Add(bestAlternativeIndex);

            Console.WriteLine(
                $" lambda in [{lambdaStart:0.######}, {lambdaEnd:0.######}] - best = x{bestAlternativeIndex + 1}" +
                $" (HL = {bestValue:0.###}, mid lambda = {lambdaMid:0.######})"
            );
        }

        Console.WriteLine();
        return winners;
    }


    static void PrintBasicPayoffTable(double[] minimumPayoffs, double[] expectedPayoffs)
    {
        Console.WriteLine("Alternative | Min Payoff | Expected Payoff");
        for (var alternativeIndex = 0; alternativeIndex < minimumPayoffs.Length; alternativeIndex++)
        {
            Console.WriteLine(
                $"   x{alternativeIndex + 1}       {minimumPayoffs[alternativeIndex],5:0.###}   " +
                $"{expectedPayoffs[alternativeIndex],10:0.###}"
            );
        }
        Console.WriteLine();
    }

    static void PrintIntersectionPoints(List<double> intersections)
    {
        Console.WriteLine("Intersection points (from HL(lambda) equation):");
        foreach (var lambda in intersections)
        {
            Console.WriteLine($"  lambda = {lambda:0.######}");
        }
        Console.WriteLine();
    }

    static void PrintHodgesLehmannCheck(double[] minimumPayoffs, double[] expectedPayoffs, Func<int, double, double> hodgesLehmannFunction)
    {
        Console.WriteLine("HL values at lambda = 0 and lambda = 1:");
        for (var alternativeIndex = 0; alternativeIndex < minimumPayoffs.Length; alternativeIndex++)
        {
            Console.WriteLine(
                $" x{alternativeIndex + 1}: HL(0) = {hodgesLehmannFunction(alternativeIndex, 0):0.###}," +
                $" HL(1) = {hodgesLehmannFunction(alternativeIndex, 1):0.###}"
            );
        }
        Console.WriteLine();
    }

    static void PrintFinalOptimalResult(HashSet<int> optimalAlternatives)
    {
        if (optimalAlternatives.Count == 1)
        {
            Console.WriteLine($"Final result: x{optimalAlternatives.First() + 1} is optimal for ALL lambda is [0,1].");
        }
        else
        {
            Console.WriteLine("Final result: optimal alternative depends on lambda.");
        }
    }
}
