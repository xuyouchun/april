/*
 *  System.ScientificComputing.dll
 *
 *  Regression: LinearRegression (the ordinary least squares, with the standard errors, the t statistics, the p-values, R squared, the test F) and LogisticRegression (the
 *  probability of a 0 or a 1, by the iterations of Newton on the likelihood). The data is a matrix x (a row for each observation, a column for each variable) and a vector y.
 *  An intercept is put in front of the coefficients when it is asked (Coefficients[0]).
 */

import System;

namespace Statistics;

using System;
using LinearAlgebra;

////////// ////////// ////////// ////////// //////////

internal static class DesignMatrix
{
    // The matrix with a column of 1 in front, when the intercept is asked.
    public static NDArray<Double> Make(NDArray<Double> x, Boolean intercept)
    {
        NDArray<Double> data = x.Rank == 1? x.Copy().Reshape(x.Length, 1) : x;

        if (!intercept)
            return data.Copy();

        Int32 rows = data.Dimension(0), columns = data.Dimension(1);
        NDArray<Double> result = new NDArray<Double>(rows, columns + 1);

        for (Int32 i = 0; i < rows; i++)
        {
            result[i, 0] = 1;
            for (Int32 j = 0; j < columns; j++)
                result[i, j + 1] = data[i, j];
        }

        return result;
    }
}

public sealed class LinearRegression
{
    // Fits y = intercept + x b (a vector x has one variable).
    public LinearRegression(NDArray<Double> x, NDArray<Double> y, Boolean intercept)
    {
        NDArray<Double> design = DesignMatrix.Make(x, intercept);
        Int32 n = design.Dimension(0), p = design.Dimension(1);

        if (y.Length != n)
            throw new ArgumentException("x and y have not the same number of observations");

        if (n <= p)
            throw new ArgumentException("the observations must be more than the coefficients");

        HasIntercept = intercept;
        Observations = n;
        Coefficients = Linalg.LeastSquares(design, y);

        Fitted = Linalg.MatMul(design, Coefficients.Copy().Reshape(p, 1)).Reshape(n);
        Residuals = y - Fitted;

        Double rss = 0, total = 0, mean = Describe.Mean(y);
        for (Int32 k = 0; k < n; k++)
        {
            rss += Residuals[k] * Residuals[k];
            total += intercept? (y[k] - mean) * (y[k] - mean) : y[k] * y[k];
        }

        DegreesOfFreedom = n - p;
        ResidualVariance = rss / DegreesOfFreedom;
        RSquared = 1 - rss / total;

        Int32 explained = intercept? p - 1 : p;
        AdjustedRSquared = 1 - (1 - RSquared) * (intercept? (n - 1.0) : n) / DegreesOfFreedom;

        NDArray<Double> covariance = Linalg.Inverse(Linalg.MatMul(design.Transpose(), design)) * ResidualVariance;
        StandardErrors = new NDArray<Double>(p);
        TStatistics = new NDArray<Double>(p);
        PValues = new NDArray<Double>(p);

        StudentT t = new StudentT(DegreesOfFreedom);
        for (Int32 k = 0; k < p; k++)
        {
            StandardErrors[k] = Math.Sqrt(covariance[k, k]);
            TStatistics[k] = Coefficients[k] / StandardErrors[k];
            PValues[k] = 2 * t.Cdf(-Math.Abs(TStatistics[k]));
        }

        // The test F of the model: all the coefficients (except the intercept) are 0.
        if (explained > 0)
        {
            Double regression = total - rss;
            FStatistic = (regression / explained) / ResidualVariance;
            FPValue = new FisherF(explained, DegreesOfFreedom).Survival(FStatistic);
        }
        else
        {
            FStatistic = Double.NaN;
            FPValue = Double.NaN;
        }
    }

    public LinearRegression(NDArray<Double> x, NDArray<Double> y) : this(x, y, true)
    {
    }

    public Boolean HasIntercept { get; private set; }

    public Int32 Observations { get; private set; }

    // The intercept first (when there is one), then a coefficient for each column.
    public NDArray<Double> Coefficients { get; private set; }

    public NDArray<Double> StandardErrors { get; private set; }

    public NDArray<Double> TStatistics { get; private set; }

    public NDArray<Double> PValues { get; private set; }

    public NDArray<Double> Fitted { get; private set; }

    public NDArray<Double> Residuals { get; private set; }

    public Int32 DegreesOfFreedom { get; private set; }

    // The variance of the residuals (the sum of the squares divided by the degrees of freedom).
    public Double ResidualVariance { get; private set; }

    public Double RSquared { get; private set; }

    public Double AdjustedRSquared { get; private set; }

    public Double FStatistic { get; private set; }

    public Double FPValue { get; private set; }

    // The predicted values for the rows of x.
    public NDArray<Double> Predict(NDArray<Double> x)
    {
        NDArray<Double> design = DesignMatrix.Make(x, HasIntercept);
        return Linalg.MatMul(design, Coefficients.Copy().Reshape(Coefficients.Length, 1)).Reshape(design.Dimension(0));
    }
}

////////// ////////// ////////// ////////// //////////

public sealed class LogisticRegression
{
    // Fits the probability of y = 1 (y is 0 or 1): 1 / (1 + exp(-(intercept + x b))).
    public LogisticRegression(NDArray<Double> x, NDArray<Double> y, Boolean intercept)
    {
        NDArray<Double> design = DesignMatrix.Make(x, intercept);
        Int32 n = design.Dimension(0), p = design.Dimension(1);

        if (y.Length != n)
            throw new ArgumentException("x and y have not the same number of observations");

        for (Int32 k = 0; k < n; k++)
        {
            if (y[k] != 0 && y[k] != 1)
                throw new ArgumentException("y must be 0 or 1");
        }

        HasIntercept = intercept;
        NDArray<Double> beta = new NDArray<Double>(p);
        NDArray<Double> information = new NDArray<Double>(p, p);

        for (Int32 iteration = 0; iteration < 100; iteration++)
        {
            NDArray<Double> gradient = new NDArray<Double>(p);
            information = new NDArray<Double>(p, p);

            for (Int32 i = 0; i < n; i++)
            {
                Double eta = 0;
                for (Int32 j = 0; j < p; j++)
                    eta += design[i, j] * beta[j];

                Double mu = 1 / (1 + Math.Exp(-eta)), w = Math.Max(mu * (1 - mu), 1e-12);

                for (Int32 j = 0; j < p; j++)
                {
                    gradient[j] += design[i, j] * (y[i] - mu);

                    for (Int32 k = 0; k < p; k++)
                        information[j, k] += w * design[i, j] * design[i, k];
                }
            }

            NDArray<Double> step = Linalg.Solve(information, gradient);
            Double size = 0;

            for (Int32 j = 0; j < p; j++)
            {
                beta[j] += step[j];
                size = Math.Max(size, Math.Abs(step[j]));
            }

            Iterations = iteration + 1;
            if (size < 1e-10)
                break;
        }

        Coefficients = beta;

        NDArray<Double> covariance = Linalg.Inverse(information);
        StandardErrors = new NDArray<Double>(p);
        ZStatistics = new NDArray<Double>(p);
        PValues = new NDArray<Double>(p);

        Normal normal = new Normal();
        for (Int32 k = 0; k < p; k++)
        {
            StandardErrors[k] = Math.Sqrt(covariance[k, k]);
            ZStatistics[k] = beta[k] / StandardErrors[k];
            PValues[k] = 2 * normal.Cdf(-Math.Abs(ZStatistics[k]));
        }

        Double logLikelihood = 0;
        for (Int32 i = 0; i < n; i++)
        {
            Double eta = 0;
            for (Int32 j = 0; j < p; j++)
                eta += design[i, j] * beta[j];

            // log(1 + exp(eta)) without the overflow.
            Double soft = eta > 0? eta + Math.Log(1 + Math.Exp(-eta)) : Math.Log(1 + Math.Exp(eta));
            logLikelihood += y[i] * eta - soft;
        }

        LogLikelihood = logLikelihood;
    }

    public LogisticRegression(NDArray<Double> x, NDArray<Double> y) : this(x, y, true)
    {
    }

    public Boolean HasIntercept { get; private set; }

    public NDArray<Double> Coefficients { get; private set; }

    public NDArray<Double> StandardErrors { get; private set; }

    public NDArray<Double> ZStatistics { get; private set; }

    public NDArray<Double> PValues { get; private set; }

    public Double LogLikelihood { get; private set; }

    public Int32 Iterations { get; private set; }

    // The probabilities of 1 for the rows of x.
    public NDArray<Double> PredictProbability(NDArray<Double> x)
    {
        NDArray<Double> design = DesignMatrix.Make(x, HasIntercept);
        Int32 n = design.Dimension(0), p = design.Dimension(1);
        NDArray<Double> result = new NDArray<Double>(n);

        for (Int32 i = 0; i < n; i++)
        {
            Double eta = 0;
            for (Int32 j = 0; j < p; j++)
                eta += design[i, j] * Coefficients[j];

            result[i] = 1 / (1 + Math.Exp(-eta));
        }

        return result;
    }
}
