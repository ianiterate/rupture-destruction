extends Node3D
## Uses Rupture as a game written in GDScript does. (The suite calls run and reads what went wrong.)

signal done

var wrong: PackedStringArray = []
var heard: PackedStringArray = []


func check(right: bool, what: String) -> void:
	if not right:
		wrong.append(what)


func column(at: Vector3) -> RuptureObject:
	var one := RuptureObject.new()
	one.Matter = load("res://addons/rupture/matter/concrete.tres")
	one.set("pieces", 20)
	var mesh := MeshInstance3D.new()
	mesh.mesh = BoxMesh.new()
	mesh.scale = Vector3(0.5, 3.0, 0.5)
	mesh.position.y = 1.5
	one.add_child(mesh)
	one.position = at
	add_child(one)
	return one


func ready_with(one: RuptureObject) -> void:
	while not one.IsReady:
		await get_tree().physics_frame


func run() -> void:
	var watcher := RuptureWatcher.new()
	watcher.Fractured.connect(func(_at, _energy, matter, _volume): heard.append(matter))
	add_child(watcher)
	await objects()
	await building()
	await replay()
	await field()
	done.emit()


func objects() -> void:
	var one := column(Vector3.ZERO)
	var two := column(Vector3(4, 0, 0))
	one.Broken.connect(func(_at): heard.append("signal"))
	await ready_with(one)
	await ready_with(two)
	check(one.get("pieces") == 20, "a setting reads as it was set")
	check(one.Mass > 100.0 and one.BreakEnergy > 0.0, "its mass and what breaks it")
	check(one.Strike(Vector3(0, 1.5, 0.25), Vector3(0, 0, -10), 1.0e6), "a blow breaks it")
	check(one.IsBroken and "signal" in heard and "Concrete" in heard, "its signal and the watcher's")
	check(two.Slice(Plane(Vector3.UP, 1.5), 0.2) == 2, "a slice makes two parts")
	check(RuptureLimits.RestoreAll() > 0 and not one.IsBroken, "all is put back")
	check(RuptureFlame.At(Vector3(0, 1.5, 0), 1.0, 1500.0, 5.0) > 0 and one.Temperature > 100.0, "heat")
	check(RuptureBuilding.Blast(Vector3(4, 1, 0.6), 6.0e6) > 0.0, "a blast frees something")
	one.free()
	two.free()


func building() -> void:
	var house := Node3D.new()
	house.set_script(load("res://addons/rupture/nodes/RuptureBuilding.cs"))
	for x in [-1.5, 1.5]:
		for z in [-1.5, 1.5]:
			part(house, Vector3(x, 1.5, z), Vector3(0.4, 3.0, 0.4))
	part(house, Vector3(0, 3.1, 0), Vector3(3.6, 0.2, 3.6))
	house.PieceMass = 150.0
	house.BakeParts()
	house.Broke.connect(func(count, _at): heard.append("broke %d" % count))
	add_child(house)
	while not house.IsReady:
		await get_tree().physics_frame
	house.ragged_break = 0.8
	check(is_equal_approx(house.ragged_break, 0.8), "a setting changes in play")
	check(house.StandingShare > 0.99 and house.WorldBounds.size.y > 3.0, "it stands")
	check(house.Remove(Vector3(1.5, 0.8, 1.5), 0.5) > 10.0, "a column is taken away")
	check(house.RemoveBox(Transform3D(Basis.IDENTITY, Vector3(-1.5, 1, 1.5)), Vector3(1, 0.4, 1)) > 10.0, "and one sawn through")
	check(house.Collapse(1.0, 0.5, 1, 0) > 0, "it is brought down")
	for i in 60:
		await get_tree().physics_frame
	check(house.StandingShare < 0.2, "it is down: %s" % house.StandingShare)
	check(house.Restore() and house.StandingShare > 0.99, "and stands again")
	var cost: Dictionary = house.ForecastImpact({"copies": 4, "falling": 2, "pattern": "slabs"})
	check(cost.frame_ms > 0.0 and cost.summary.length() > 50, "what it would cost")
	house.free()


func part(under: Node3D, at: Vector3, size: Vector3) -> void:
	var mesh := MeshInstance3D.new()
	mesh.mesh = BoxMesh.new()
	mesh.mesh.size = size
	mesh.position = at
	under.add_child(mesh)


func replay() -> void:
	var one := column(Vector3(0, 0, 0))
	await ready_with(one)
	var film := RuptureReplay.new()
	add_child(film)
	film.Record()
	one.Break(Vector3(0, 1.5, 0), Vector3(0, 0, -4))
	for i in 25:
		await get_tree().physics_frame
	film.Stop()
	check(film.Duration > 0.3 and film.Bodies > 5, "it recorded: %s s" % film.Duration)
	film.Finished.connect(func(backwards): heard.append("back" if backwards else "forth"))
	film.Rewind(4.0)
	for i in 30:
		await get_tree().physics_frame
	check("back" in heard, "it ran back to the start")
	film.free()
	one.free()


func field() -> void:
	var one := column(Vector3.ZERO)
	await ready_with(one)
	var zone := RuptureZone.new()
	zone.set("from_start", false)
	zone.set("damage", 400.0)
	zone.set("lasts", 0.2)
	zone.set("shake", 0.2)
	add_child(zone)
	await get_tree().physics_frame
	check(not zone.Acting and zone.StrengthAt(Vector3.UP) == 0.0, "a field that waits does nothing")
	zone.Fire()
	var shaken := 0.0
	var damage := 0.0
	for i in 20:
		await get_tree().physics_frame
		shaken = maxf(shaken, zone.ShakingAt(Vector3.UP).length())
		damage += zone.DamageAt(Vector3.UP)
	check(one.IsBroken and damage > 0.0, "it breaks what stands in it")
	check(shaken > 0.1, "and shakes the ground: %s" % shaken)
	check(not zone.Acting, "and is over")
	zone.free()
	one.free()
