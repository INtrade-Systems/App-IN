SELECT r.ID, r.Clausula,
CASE WHEN r.Realizado = 1 THEN N'Sí' ELSE N'No' END AS Realizado,
ISNULL(e.Resultado_actual, N'Sin evaluar') AS Resultado
FROM REQUERIMIENTO r
LEFT JOIN ESTATUS_REQUERIMIENTO e ON e.ID = r.ID
WHERE r.Codigo_Maestro = 16
ORDER BY r.ID;