shader_type canvas_item;

// Бесшовная текстура шума: R/G — облака туманностей, B — мелкая космическая пыль
uniform sampler2D u_noise_tex : repeat_enable, filter_linear_mipmap;

// Смещения UV для 3 слоёв параллакса (передаются из C# в диапазоне [0, 1))
uniform vec2 u_offset_far = vec2(0.0);
uniform vec2 u_offset_mid = vec2(0.0);
uniform vec2 u_offset_near = vec2(0.0);

// Логический размер экрана для сохранения круглых пропорций звёзд при expand
uniform vec2 u_viewport_size = vec2(720.0, 1280.0);
uniform float u_time = 0.0;

// Безопасный детерминированный хэш для мобильных GPU (вход всегда в малом диапазоне)
vec2 hash22(vec2 p) {
	vec3 p3 = fract(vec3(p.xyx) * vec3(0.1031, 0.1030, 0.0973));
	p3 += dot(p3, p3.yzx + 33.33);
	return fract((p3.xx + p3.yz) * p3.zy);
}

// Процедурный тайловый слой звёзд без текстурных швов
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
	float glow = smoothstep(radius, radius * 0.12, dist);
	float twinkle = 0.78 + 0.22 * sin(u_time * (1.2 + rnd.y * 2.5) + rnd.x * 31.4);
	return glow * twinkle;
}

void fragment() {
	vec2 pixel_pos = UV * u_viewport_size;

	// Глубокий фон пустоты
	vec3 col = vec3(0.016, 0.022, 0.047);

	// Слой 1: редкие туманности (дальний параллакс)
	vec2 neb_uv1 = pixel_pos / 1152.0 + u_offset_far;
	vec2 neb_uv2 = pixel_pos / 896.0 + u_offset_far * 1.2 + vec2(0.37, 0.61);
	float n1 = texture(u_noise_tex, neb_uv1).r;
	float n2 = texture(u_noise_tex, neb_uv2).g;
	float nebula_mask = smoothstep(0.32, 0.82, n1 * n2 * 1.75);
	vec3 nebula_col = mix(vec3(0.07, 0.04, 0.18), vec3(0.02, 0.16, 0.24), n2);
	col += nebula_col * nebula_mask * 0.65;

	// Слой 2: далёкие мелкие звёзды
	float far_stars = star_layer(pixel_pos / 512.0 + u_offset_far, 14.0, 0.80, 0.10);
	col += vec3(0.70, 0.82, 1.0) * far_stars * 0.65;

	// Слой 2.5: средние звёзды с лёгким неоновым оттенком
	float mid_stars = star_layer(pixel_pos / 512.0 + u_offset_mid, 8.0, 0.86, 0.11);
	col += vec3(0.55, 0.94, 1.0) * mid_stars * 0.90;

	// Слой 3: ближняя космическая пыль и крупные пылинки
	vec2 dust_uv = pixel_pos / 448.0 + u_offset_near;
	float dust = texture(u_noise_tex, dust_uv).b;
	float dust_wisps = smoothstep(0.45, 0.95, dust);
	float near_specks = star_layer(pixel_pos / 384.0 + u_offset_near, 6.0, 0.91, 0.13);
	col += vec3(0.18, 0.55, 0.78) * dust_wisps * 0.16;
	col += vec3(0.85, 0.96, 1.0) * near_specks * 0.85;

	COLOR = vec4(col, 1.0);
}

