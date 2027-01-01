// What a pencil drew (Journal/Scribble.cs), as far as its lead has come: each point has in UV.x how much line there was before it, so a
// drawing is made once and scribbles itself in by one number.
shader_type canvas_item;

uniform float lead = 1e9;

void fragment() {
	if (UV.x > lead) discard;
}
