SELECT r.Codigo_Maestro, e.ID, r.Clausula, e.Resultado_actual
FROM ESTATUS_REQUERIMIENTO e
JOIN REQUERIMIENTO r ON r.ID = e.ID
WHERE e.Resultado_actual LIKE N'%Parcial%' OR e.Resultado_actual LIKE N'%Pendiente%'
ORDER BY r.Codigo_Maestro, e.ID;
