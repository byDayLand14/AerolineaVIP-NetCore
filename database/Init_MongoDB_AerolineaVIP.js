const base = db.getSiblingDB("AerolineaVIP_MongoDB");
const colecciones = ["aeropuertos", "rutas", "aeronaves", "vuelos", "itinerarios", "pasajeros", "reservas", "reservaPasajeroVuelo", "compras", "pagos", "checkIn", "comprobantes"];
for (const nombre of colecciones) {
    if (!base.getCollectionNames().includes(nombre)) base.createCollection(nombre);
}

base.aeropuertos.createIndex({ Codigo: 1 }, { unique: true });
base.aeronaves.createIndex({ Matricula: 1 }, { unique: true });
base.pasajeros.createIndex({ Identificacion: 1 }, { unique: true });
base.vuelos.createIndex({ Fecha: 1, RutaId: 1 });
base.vuelos.createIndex({ AeronaveId: 1, Fecha: 1 });
base.reservas.createIndex({ VueloId: 1, TitularId: 1 });
base.reservaPasajeroVuelo.createIndex({ VueloId: 1, Asiento: 1 }, { unique: true });
base.checkIn.createIndex({ AsignacionId: 1 }, { unique: true });
base.pagos.createIndex({ CompraId: 1, Estado: 1 });

base.aeropuertos.updateOne({ Codigo: "UIO" }, { $setOnInsert: { Nombre: "Aeropuerto Internacional Mariscal Sucre", Ciudad: "Quito", Pais: "Ecuador" } }, { upsert: true });
base.aeropuertos.updateOne({ Codigo: "GYE" }, { $setOnInsert: { Nombre: "Aeropuerto Internacional Jose Joaquin de Olmedo", Ciudad: "Guayaquil", Pais: "Ecuador" } }, { upsert: true });
base.aeropuertos.updateOne({ Codigo: "MEC" }, { $setOnInsert: { Nombre: "Aeropuerto Internacional Eloy Alfaro", Ciudad: "Manta", Pais: "Ecuador" } }, { upsert: true });
base.aeropuertos.updateOne({ Codigo: "GPS" }, { $setOnInsert: { Nombre: "Galapagos (supuesto DP-01)", Ciudad: "Galapagos", Pais: "Ecuador" } }, { upsert: true });

for (const matricula of ["HC-VIP1", "HC-VIP2", "HC-VIP3"]) {
    base.aeronaves.updateOne({ Matricula: matricula }, { $setOnInsert: { Modelo: "Embraer Phenom 300E", Capacidad: NumberInt(7), Estado: "Disponible" } }, { upsert: true });
}

const rutas = [
    ["UIO", "GYE", "2,4,6", "09:00,19:00", 60, "450"],
    ["GYE", "UIO", "2,4,6", "14:00", 60, "450"],
    ["UIO", "MEC", "1,3,5", "09:00,19:00", 60, "450"],
    ["MEC", "UIO", "1,3,5", "14:00", 60, "450"],
    ["UIO", "GYE", "7", "09:00", 60, "450"],
    ["GYE", "GPS", "7", "11:00", 120, "650"],
    ["GPS", "GYE", "7", "15:00", 120, "650"],
    ["GYE", "UIO", "7", "18:00", 60, "450"]
];
for (const [origen, destino, dias, horas, minutos, precio] of rutas) {
    const clave = { OrigenId: base.aeropuertos.findOne({ Codigo: origen })._id, DestinoId: base.aeropuertos.findOne({ Codigo: destino })._id, DiasOperacion: dias };
    base.rutas.updateOne(clave, { $setOnInsert: { Horarios: horas, DuracionMinutos: NumberInt(minutos), Precio: NumberDecimal(precio), Activa: true } }, { upsert: true });
}
