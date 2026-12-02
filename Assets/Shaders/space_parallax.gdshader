shader_type canvas_item;

// Смещения UV для 3 слоёв параллакса (передаются из C# в диапазоне [0, 1))
uniform vec2 u_offset_far = vec2(0.0);
uniform vec2 u_offset_mid = vec2(0.0);
uniform vec2 u_offset_near = vec2(0.0);

// Логический размер экрана для сохранения круглых пропорций звёзд при expand
uniform vec2 u_viewport_size = vec2(720.0, 1280.0);
uniform float u_time = 0.0;

const float TWO_PI = 6.28318530718;

// Безопасный детерминированный хэш для звёзд и дизеринга
vec2 hash22(vec2 p) {
	vec3 p3 = fract(vec3(p.xyx) * vec3(0.1031, 0.1030, 0.0973));
	p3 += dot(p3, p3.yzx + 33.33);
	return fract((p3.xx + p3.yz) * p3.zy);
}

// Бесшовный аналитический мягкий шум без текстурной пикселизации
float smooth_cloud(vec2 tile_uv) {
	vec2 a = fract(tile_uv) * TWO_PI;
	vec2 warp = vec2(
		sin(a.y + 0.55 * cos(a.x)),
		cos(a.x - 0.45 * sin(a.y))
	);
	float f1 = 0.5 + 0.5 * sin(a.x + warp.x * 0.85);
	float f2 = 0.5 + 0.5 * cos(a.y - a.x + warp.y * 0.90);
	float f3 = 0.5 + 0.5 * sin(2.0 * a.x + a.y + 1.2);
	return (f1 * 0.48 + f2 * 0.36 + f3 * 0.16);
}

// Процедурный слой звёзд с мягким экспоненциальным ореолом
float star_layer(vec2 tile_uv, float cells, float density_threshold, float base_radius) {
	vec2 scaled = fract(tile_uv) * cells;
	vec2 cell = mod(floor(scaled), cells);
	vec2 local = fract(scaled) - 0.5;

	vec2 rnd = hash22(cell);
	if (rnd.x < density_threshold) {
		return 0.0;
	}

	vec2 offset = (rnd - 0.5) * 0.62;
	float dist = length(local - offset);
	float radius = base_radius * (0.55 + 0.65 * fract(rnd.y * 17.3));

	float core = exp(-(dist * dist) / (radius * radius * 0.42));
	float halo = exp(-dist / (radius * 1.15)) * 0.28;
	float twinkle = 0.80 + 0.20 * sin(u_time * (1.2 + rnd.y * 2.2) + rnd.x * 31.4);
	return clamp((core + halo) * twinkle, 0.0, 1.0);
}

void fragment() {
	vec2 pixel_pos = UV * u_viewport_size;

	// Глубокий фон пустоты
	vec3 col = vec3(0.015, 0.020, 0.044);

	// Слой 1: мягкие редкие туманности (бесконечное разрешение без пикселизации)
	float n1 = smooth_cloud(pixel_pos / 1152.0 + u_offset_far);
	float n2 = smooth_cloud(pixel_pos / 896.0 + u_offset_far * 1.2 + vec2(0.37, 0.61));
	float nebula_raw = clamp((n1 * n2 - 0.14) / 0.58, 0.0, 1.0);
	float nebula_mask = nebula_raw * nebula_raw * (3.0 - 2.0 * nebula_raw);
	vec3 nebula_col = mix(vec3(0.06, 0.03, 0.16), vec3(0.02, 0.13, 0.21), n2);
	col += nebula_col * nebula_mask * 0.52;

	// Слой 2: далёкие мелкие звёзды
	float far_stars = star_layer(pixel_pos / 512.0 + u_offset_far, 14.0, 0.80, 0.09);
	col += vec3(0.68, 0.80, 1.0) * far_stars * 0.55;

	// Слой 2.5: средние звёзды
	float mid_stars = star_layer(pixel_pos / 512.0 + u_offset_mid, 8.0, 0.87, 0.10);
	col += vec3(0.55, 0.90, 1.0) * mid_stars * 0.78;

	// Слой 3: очень мягкая ближняя дымка и редкие крупные пылинки
	float mist_a = smooth_cloud(pixel_pos / 640.0 + u_offset_near);
	float mist_b = smooth_cloud(pixel_pos / 480.0 + u_offset_near * 1.15 + vec2(0.52, 0.19));
	float mist = clamp((mist_a * mist_b - 0.22) / 0.55, 0.0, 1.0);
	mist = mist * mist * (3.0 - 2.0 * mist);
	col += vec3(0.09, 0.30, 0.46) * mist * 0.14;

	float near_specks = star_layer(pixel_pos / 384.0 + u_offset_near, 6.0, 0.92, 0.11);
	col += vec3(0.85, 0.96, 1.0) * near_specks * 0.68;

	// Лёгкий дизеринг убирает 8-битные ступеньки (бандинг) на тёмном градиенте
	float dither = (hash22(FRAGCOORD.xy).x - 0.5) / 255.0;
	col = clamp(col + vec3(dither), 0.0, 1.0);

	COLOR = vec4(col, 1.0);
}
