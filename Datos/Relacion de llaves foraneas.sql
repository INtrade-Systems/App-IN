SELECT fk.name AS Relacion, OBJECT_NAME(fk.parent_object_id) AS Tabla,
OBJECT_NAME(fk.referenced_object_id) AS Apunta_a,
fk.delete_referential_action_desc AS Al_borrar
FROM sys.foreign_keys fk
ORDER BY Tabla;
