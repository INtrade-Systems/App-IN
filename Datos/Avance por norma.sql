SELECT Norma, COUNT(*) AS Total, SUM(CAST(Realizado AS INT)) AS Realizados,
CAST(100.0 * SUM(CAST(Realizado AS INT)) / COUNT(*) AS DECIMAL(5,1)) AS Porcentaje
FROM REQUERIMIENTO
GROUP BY Norma;
