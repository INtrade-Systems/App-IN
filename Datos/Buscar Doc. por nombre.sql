SELECT Codigo, Documento_Maestro, Tipo, Prioridad
FROM DOCUMENTO_MAESTRO
WHERE Documento_Maestro COLLATE Modern_Spanish_CI_AI LIKE '%riesgos%';