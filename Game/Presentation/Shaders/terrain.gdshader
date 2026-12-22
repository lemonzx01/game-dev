// Isometric ground (ISO). Paints the terrain per art pixel (Iso.ArtPixel) instead of per diamond tile, so borders between
// grass, forest, rock, snow and water are organic and shores get sand banks. The surfaces are the drawn ones in `tiles`
// (tools/art/import_iso_art.py); sand and paths, which nobody has drawn, are painted here. MapRenderer bakes one signed distance field per
// terrain class (in cells, + inside, - outside) into `fields`: r water, g forest, b mountain, a snow. Bilinear sampling of
// a distance field gives smooth contours; a low-frequency noise warp makes them wander. The class at every cell centre
// matches the simulation map: the warp moves a sample at most 0.25 cell per axis, which keeps even a lone one-cell pond
// or grove over its own centre, and sand banks only ever cover grass (MapRenderer.GroundClassAt checks the decode
// without the warp; the warp bound is argued here, not tested). Lit like any
// sprite: the day/night CanvasModulate and the town lamps' 2D lights fall on the ground too.
// `marks` (GroundMarks, 4 texels per cell) adds what towns do to the ground: r dirt paths and yards, g furrowed soil under
// farm plots. Soil keeps the plots' straight edges; paths wobble a little.
shader_type canvas_item;

uniform sampler2D fields : filter_linear, repeat_disable;
uniform sampler2D marks : filter_linear, repeat_disable;
uniform vec2 map_size = vec2(128.0, 128.0);
uniform float snow_cover = 0.0; // share of the open ground under snow, in winter (MapRenderer.SnowCover)
// The drawn surfaces, one layer each; a layer is one cell's drawing laid out so that it repeats plainly in x and y.
uniform sampler2DArray tiles : filter_linear_mipmap, repeat_enable;
const int GRASS = 0, FOREST = 1, ROCK = 2, SNOW = 3, SHALLOW = 4, DEEP = 5, SOIL = 6; // MapRenderer.Surfaces
const vec2 TILE = vec2(204.0, 102.0); // art pixels in a cell's diamond
const float ART = 204.0 / 64.0;       // art pixels per world pixel (1 / Iso.ArtPixel)

varying vec2 world;

void vertex() {
	world = (MODEL_MATRIX * vec4(VERTEX, 0.0, 1.0)).xy;
}

float hash(vec2 p) {
	uvec2 q = uvec2(ivec2(floor(p)) + ivec2(65536));
	uint h = q.x * 1597334677u ^ q.y * 3812015801u;
	h = h * 747796405u + 2891336453u;
	h = ((h >> ((h >> 28u) + 4u)) ^ h) * 277803737u;
	h = (h >> 22u) ^ h;
	return float(h) * (1.0 / 4294967295.0);
}

float vnoise(vec2 p) {
	vec2 i = floor(p);
	vec2 f = fract(p);
	f = f * f * (3.0 - 2.0 * f);
	return mix(mix(hash(i), hash(i + vec2(1.0, 0.0)), f.x), mix(hash(i + vec2(0.0, 1.0)), hash(i + vec2(1.0, 1.0)), f.x), f.y);
}

float fbm(vec2 p) {
	return vnoise(p) * 0.55 + vnoise(p * 2.03 + 17.1) * 0.3 + vnoise(p * 4.07 + 5.3) * 0.15;
}

// Four hard tones from dark to light (pixel art: no gradients).
vec3 tone4(float t, vec3 a, vec3 b, vec3 c, vec3 d) {
	return t < 0.36 ? a : t < 0.52 ? b : t < 0.68 ? c : d;
}

// A drawn surface at an art pixel. It is a single cell's drawing, so plainly repeated it shows as a grid. Patches with
// wandering borders each take it at another offset instead, which hides the grid and keeps every drawn pixel whole.
vec3 surface(int layer, vec2 art, vec2 cell, float size, float patches, float lod) {
	float k = floor(fbm(cell * size + float(layer) * 13.7) * patches);
	vec2 shift = floor(vec2(hash(vec2(k, float(layer))), hash(vec2(k + 57.0, float(layer)))) * TILE);
	return textureLod(tiles, vec3((art + shift) / TILE, float(layer)), lod).rgb;
}

// Drawn pure white, which the warm light of day would turn to sand.
vec3 snow(vec2 art, vec2 cell, float lod) {
	return surface(SNOW, art, cell, 0.8, 9.0, lod) * vec3(0.88, 0.95, 1.0);
}

void fragment() {
	if (texture(TEXTURE, UV).a < 0.5) discard; // outside the tile's diamond (its neighbours paint there; keeps the map edge clean)
	vec2 art = world * ART;
	float covered = fwidth(world.x) * ART;        // art pixels under one screen pixel
	if (covered < 1.001) art = floor(art) + 0.5;  // enlarged, art pixels stay hard-edged
	float lod = covered < 2.001 ? 0.0 : log2(covered); // as MapRenderer does for the sprites
	vec2 px = art / ART;
	vec2 cell = vec2(px.x / 32.0 + px.y / 16.0, px.y / 16.0 - px.x / 32.0) * 0.5;
	vec2 warp = vec2(fbm(cell * 1.3), fbm(cell * 1.3 + 31.7)) - 0.5;
	warp += (vec2(vnoise(cell * 5.0 + 3.1), vnoise(cell * 5.0 + 9.4)) - 0.5) * 0.25;
	vec4 sd = texture(fields, (cell + warp * 0.4) / map_size) * 8.0 - 4.0;

	// Zoomed out a screen pixel covers several art pixels; painted single-pixel detail (sand grains, pebbles) would twinkle
	// while panning, so it fades out there.
	float detail = 1.0 - smoothstep(2.0, 5.0, covered);
	float grain = mix(0.5, hash(floor(art / 2.0)), detail);
	float big = fbm(cell * 0.45);              // meadow-sized patches
	float t = fbm(px / 10.0) * 0.6 + big * 0.4 + (grain - 0.5) * 0.05;
	vec3 col;

	if (sd.r > 0.0) {
		// Water: a light lip at the waterline, a shallow band, then deep water. Rows of pixels sway a little.
		vec2 sway = art + vec2(floor(sin(TIME * 0.8 + art.y * 0.12 + art.x * 0.02) * 1.5 + 0.5), 0.0);
		if (sd.r < 0.05) col = vec3(0.82, 0.95, 0.94);
		else if (sd.r < 0.42 + (big - 0.5) * 0.2) col = surface(SHALLOW, sway, cell, 0.9, 9.0, lod);
		else col = surface(DEEP, sway, cell, 0.7, 7.0, lod);
	} else if (sd.r > -0.08 && sd.g <= 0.0) {
		col = vec3(0.67, 0.55, 0.37); // wet sand at the waterline (forests run straight down to the water)
	} else if (sd.r > -0.34 + (t - 0.5) * 0.25 && sd.g <= 0.0 && sd.b <= 0.0 && sd.a <= 0.0) {
		col = grain > 0.96 ? vec3(0.80, 0.68, 0.48) : t < 0.5 ? vec3(0.86, 0.76, 0.56) : vec3(0.90, 0.80, 0.61);
	} else {
		float m = max(sd.g, max(sd.b, sd.a));
		// Wide, faint, hard-edged lighter and darker areas keep large stretches from looking even.
		float shade = big < 0.44 ? 0.93 : big < 0.56 ? 1.0 : 1.06;
		if (m > 0.0 && m == sd.g) col = surface(FOREST, art, cell, 1.1, 9.0, lod) * shade;
		else if (m > 0.0 && m == sd.b) col = surface(ROCK, art, cell, 0.8, 7.0, lod) * shade;
		else if (m > 0.0) col = snow(art, cell, lod);
		else {
			col = surface(GRASS, art, cell, 1.1, 11.0, lod) * shade;
			if (sd.g > -0.22) col *= 0.90; // undergrowth: grass darkens a little towards forests
		}
		// Winter: patches of snow that spread and shrink. Some ground always shows, so the land still reads.
		if (snow_cover > 0.0 && fbm(cell * 0.9 + 71.3) + (fbm(px / 7.0) - 0.5) * 0.25 < snow_cover * (m > 0.0 && m == sd.g ? 0.44 : 0.56)) col = snow(art, cell, lod);
	}
	vec2 uv = cell / map_size;
	float soil = texture(marks, uv).g;
	if (soil > 0.5) {
		// Plots are grass cells in the simulation: soil fills the whole cell, so the warped waterline never cuts into a
		// fenced field. Laid exactly on the cells, so that its furrows run on from plot to plot and under the crops' rows.
		col = textureLod(tiles, vec3(art / TILE, float(SOIL)), lod).rgb;
	} else if (sd.r <= -0.08) { // land (not water or the wet line)
		vec2 wobble = (vec2(vnoise(cell * 3.0 + 11.0), vnoise(cell * 3.0 + 23.0)) - 0.5) * 0.12;
		float path = texture(marks, uv + wobble / map_size).r;
		if (path > 0.40 + (grain - 0.5) * 0.08) {
			col = tone4(t, vec3(0.49, 0.38, 0.25), vec3(0.58, 0.46, 0.30), vec3(0.62, 0.49, 0.32), vec3(0.67, 0.54, 0.35));
			if (grain > 0.98) col = vec3(0.72, 0.68, 0.60); // a pebble
		} else if (path > 0.24 && grain > 0.4) {
			col = mix(col, vec3(0.55, 0.47, 0.30), 0.55); // trodden edge
		}
	}
	COLOR = vec4(col, 1.0);
}
