// Isometric ground (ISO). Paints the terrain per world pixel instead of per diamond tile, so borders between grass,
// forest, rock, snow and water are organic and shores get sand banks. MapRenderer bakes one signed distance field per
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

void fragment() {
	if (texture(TEXTURE, UV).a < 0.5) discard; // outside the tile's diamond (its neighbours paint there; keeps the map edge clean)
	vec2 px = floor(world) + 0.5; // one colour per world pixel keeps it crisp at any zoom
	vec2 cell = vec2(px.x / 32.0 + px.y / 16.0, px.y / 16.0 - px.x / 32.0) * 0.5;
	vec2 warp = vec2(fbm(cell * 1.3), fbm(cell * 1.3 + 31.7)) - 0.5;
	warp += (vec2(vnoise(cell * 5.0 + 3.1), vnoise(cell * 5.0 + 9.4)) - 0.5) * 0.25;
	vec4 sd = texture(fields, (cell + warp * 0.4) / map_size) * 8.0 - 4.0;

	// Zoomed out a screen pixel covers several world pixels; single-pixel detail (specks, flowers, pebbles, ripples,
	// furrow stripes) would twinkle while panning, so it fades out there.
	float detail = 1.0 - smoothstep(1.0, 2.0, fwidth(world.x));
	float grain = mix(0.5, hash(px), detail);
	float big = fbm(cell * 0.45);              // meadow-sized patches
	float t = fbm(px / 10.0) * 0.6 + big * 0.4 + (grain - 0.5) * 0.05;
	vec3 col;

	if (sd.r > 0.0) {
		// Water: a light lip at the waterline, a shallow band, then deep water with slow drifting ripples.
		if (sd.r < 0.06) col = vec3(0.70, 0.88, 0.89);
		else if (sd.r < 0.42 + (big - 0.5) * 0.2) col = t < 0.5 ? vec3(0.42, 0.68, 0.74) : vec3(0.48, 0.74, 0.79);
		else {
			col = tone4(t * 0.9 + 0.05, vec3(0.15, 0.23, 0.31), vec3(0.18, 0.27, 0.35), vec3(0.20, 0.29, 0.37), vec3(0.22, 0.32, 0.41));
			float ripple = vnoise(vec2(px.x * 0.11 + TIME * 0.25, px.y * 0.55));
			if (detail > 0.5 && ripple > 0.80 && mod(px.y, 3.0) < 1.0) col = vec3(0.33, 0.46, 0.56);
		}
	} else if (sd.r > -0.08 && sd.g <= 0.0) {
		col = vec3(0.67, 0.55, 0.37); // wet sand at the waterline (forests run straight down to the water)
	} else if (sd.r > -0.34 + (t - 0.5) * 0.25 && sd.g <= 0.0 && sd.b <= 0.0 && sd.a <= 0.0) {
		col = grain > 0.93 ? vec3(0.80, 0.68, 0.48) : t < 0.5 ? vec3(0.86, 0.76, 0.56) : vec3(0.90, 0.80, 0.61);
	} else {
		float m = max(sd.g, max(sd.b, sd.a));
		if (m > 0.0 && m == sd.g) {
			// Forest floor: dark moss with leaf litter; lighter right at the edge so the canopy line reads.
			col = tone4(t, vec3(0.16, 0.22, 0.12), vec3(0.19, 0.25, 0.14), vec3(0.23, 0.29, 0.16), vec3(0.27, 0.33, 0.18));
			if (sd.g < 0.10) col = vec3(0.30, 0.37, 0.19);
			if (grain > 0.975) col = vec3(0.36, 0.28, 0.16);
		} else if (m > 0.0 && m == sd.b) {
			col = tone4(t, vec3(0.36, 0.37, 0.39), vec3(0.42, 0.43, 0.45), vec3(0.47, 0.48, 0.50), vec3(0.54, 0.55, 0.57));
			float pebble = hash(floor(px / 2.0) + 7.0) * detail;
			if (pebble > 0.93) col = mod(px.y, 2.0) < 1.0 ? vec3(0.63, 0.64, 0.66) : vec3(0.28, 0.29, 0.31);
			if (sd.b < 0.07) col = vec3(0.33, 0.34, 0.33);
		} else if (m > 0.0) {
			col = tone4(t, vec3(0.80, 0.87, 0.92), vec3(0.87, 0.93, 0.96), vec3(0.92, 0.97, 0.98), vec3(0.95, 0.99, 1.0));
			if (sd.a < 0.07) col = vec3(0.72, 0.79, 0.84);
		} else {
			// Grass: four greens in soft patches, sparse dark tufts, bright blades and the odd flower.
			col = tone4(t, vec3(0.36, 0.40, 0.20), vec3(0.42, 0.47, 0.24), vec3(0.46, 0.52, 0.26), vec3(0.52, 0.58, 0.29));
			if (grain > 0.993) col = vec3(0.30, 0.35, 0.17);
			else if (grain < 0.006) col = vec3(0.60, 0.66, 0.34);
			else if (grain < 0.0072 && big > 0.55) col = vec3(0.86, 0.78, 0.36);
			// Grass darkens a little towards forests (undergrowth).
			if (sd.g > -0.22 && grain > 0.5) col *= 0.88;
		}
	}
	vec2 uv = cell / map_size;
	float soil = texture(marks, uv).g;
	if (soil > 0.5) {
		// Plots are grass cells in the simulation: soil fills the whole cell, so the warped waterline never cuts into a
		// fenced field. Furrows run along the x axis (down-right on screen): dark trench, ridge, lit ridge top.
		float row = fract(cell.y * 3.0);
		col = row < 0.42 ? vec3(0.29, 0.21, 0.15) : row < 0.62 ? vec3(0.38, 0.27, 0.19) : vec3(0.47, 0.35, 0.24);
		if (detail < 0.5) col = vec3(0.38, 0.27, 0.19);
		if (grain > 0.97) col = vec3(0.55, 0.43, 0.30);
	} else if (sd.r <= -0.08) { // land (not water or the wet line)
		vec2 wobble = (vec2(vnoise(cell * 3.0 + 11.0), vnoise(cell * 3.0 + 23.0)) - 0.5) * 0.12;
		float path = texture(marks, uv + wobble / map_size).r;
		if (path > 0.40 + (grain - 0.5) * 0.08) {
			col = tone4(t, vec3(0.49, 0.38, 0.25), vec3(0.58, 0.46, 0.30), vec3(0.62, 0.49, 0.32), vec3(0.67, 0.54, 0.35));
			if (grain > 0.975) col = vec3(0.72, 0.68, 0.60); // a pebble
		} else if (path > 0.24 && grain > 0.4) {
			col = mix(col, vec3(0.55, 0.47, 0.30), 0.55); // trodden edge
		}
	}
	COLOR = vec4(col, 1.0);
}
