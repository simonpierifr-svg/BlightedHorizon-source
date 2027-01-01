extends SceneTree
## Range les deux images de détail en ressources avec mipmaps (aucun import nécessaire).
func _init() -> void:
	var d := OS.get_cmdline_user_args()[0]
	for n: String in ["detail_peau", "detail_tissu"]:
		var i := Image.load_from_file("%s/%s.png" % [d, n]); i.generate_mipmaps()
		print(n, " ", ResourceSaver.save(ImageTexture.create_from_image(i), "res://infectes/textures/%s.res" % n, ResourceSaver.FLAG_COMPRESS))
	quit()
