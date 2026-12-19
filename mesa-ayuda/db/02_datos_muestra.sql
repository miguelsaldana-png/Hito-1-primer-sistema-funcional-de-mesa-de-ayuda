-- Datos FICTICIOS de muestra. Ejecutar después de 01_crear_base.sql
USE mesa_ayuda;

INSERT INTO categoria (id, nombre) VALUES (1,'Hardware'),(2,'Software'),(3,'Redes'),(4,'Cuentas y accesos');

INSERT INTO tecnico (id, nombre, especialidad, activo) VALUES
 (1,'Ana Pérez','Redes',1),
 (2,'Luis Gómez','Hardware',1),
 (3,'Marta Ríos','Software',1),
 (4,'Luis Gómez','Cuentas y accesos',0),  -- mismo nombre que el 2, distinto técnico, INACTIVO
 (5,'Carlos Núñez','Soporte general',1);  -- activo, sin tickets asignados

-- 40 tickets de volumen (todos en estado inicial "Nuevo", sin historial) para probar reportes de varias páginas
INSERT INTO ticket (titulo, descripcion, categoria_id, prioridad_id, estado_id, tecnico_id, fecha_creacion)
WITH RECURSIVE n(i) AS (SELECT 1 UNION ALL SELECT i+1 FROM n WHERE i < 40)
SELECT CONCAT('Solicitud de prueba ', i),
       CONCAT('Descripción ficticia de la solicitud número ', i),
       1 + (i MOD 4), 1 + (i MOD 3), 1,
       CASE i MOD 5 WHEN 0 THEN NULL WHEN 1 THEN 1 WHEN 2 THEN 2 WHEN 3 THEN 3 ELSE 1 END,
       DATE_SUB(NOW(3), INTERVAL i DAY)
FROM n;

-- Ticket 41: en atención, con historial y comentario
INSERT INTO ticket (id,titulo,descripcion,categoria_id,prioridad_id,estado_id,tecnico_id,fecha_creacion)
VALUES (41,'Impresora no imprime','La impresora de contabilidad no responde.',1,2,2,2,DATE_SUB(NOW(3), INTERVAL 5 DAY));
INSERT INTO cambio_estado (ticket_id,estado_anterior_id,estado_nuevo_id,motivo,fecha_cambio)
VALUES (41,1,2,'Se inicia la revisión del equipo.',DATE_SUB(NOW(3), INTERVAL 4 DAY));
INSERT INTO comentario (ticket_id,texto,fecha) VALUES (41,'Se reemplazó el cable USB; falta probar con el controlador nuevo.',DATE_SUB(NOW(3), INTERVAL 3 DAY));

-- Ticket 42: CERRADO, responsable hoy inactivo (al reabrir quedará sin asignar)
INSERT INTO ticket (id,titulo,descripcion,categoria_id,prioridad_id,estado_id,tecnico_id,fecha_creacion,fecha_cierre)
VALUES (42,'Sin acceso al correo','El usuario no puede iniciar sesión.',4,1,4,4,DATE_SUB(NOW(3), INTERVAL 10 DAY),DATE_SUB(NOW(3), INTERVAL 8 DAY));
INSERT INTO cambio_estado (ticket_id,estado_anterior_id,estado_nuevo_id,motivo,fecha_cambio) VALUES
 (42,1,2,'Se atiende la solicitud.',DATE_SUB(NOW(3), INTERVAL 9 DAY)),
 (42,2,4,'Se restableció la contraseña y se verificó el acceso.',DATE_SUB(NOW(3), INTERVAL 8 DAY));
INSERT INTO comentario (ticket_id,texto,fecha) VALUES (42,'El usuario confirmó que ya puede ingresar.',DATE_SUB(NOW(3), INTERVAL 7 DAY));

-- Ticket 43: en atención con responsable INACTIVO (conserva responsable; se puede reasignar)
INSERT INTO ticket (id,titulo,descripcion,categoria_id,prioridad_id,estado_id,tecnico_id,fecha_creacion)
VALUES (43,'Pantalla parpadea','El monitor de recepción parpadea.',1,3,2,4,DATE_SUB(NOW(3), INTERVAL 6 DAY));
INSERT INTO cambio_estado (ticket_id,estado_anterior_id,estado_nuevo_id,motivo,fecha_cambio)
VALUES (43,1,2,'Se inicia diagnóstico.',DATE_SUB(NOW(3), INTERVAL 5 DAY));

-- Ticket 44: cerrado y activo (probar reapertura con responsable que continúa activo)
INSERT INTO ticket (id,titulo,descripcion,categoria_id,prioridad_id,estado_id,tecnico_id,fecha_creacion,fecha_cierre)
VALUES (44,'Instalar antivirus','Instalar antivirus en equipo nuevo.',2,3,4,3,DATE_SUB(NOW(3), INTERVAL 7 DAY),DATE_SUB(NOW(3), INTERVAL 6 DAY));
INSERT INTO cambio_estado (ticket_id,estado_anterior_id,estado_nuevo_id,motivo,fecha_cambio)
VALUES (44,1,4,'Antivirus instalado y actualizado.',DATE_SUB(NOW(3), INTERVAL 6 DAY));
