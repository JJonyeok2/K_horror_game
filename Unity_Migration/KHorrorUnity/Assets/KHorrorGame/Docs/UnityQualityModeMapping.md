# Unity Quality Mode Mapping

This guide maps the Godot reference setting in `project.godot` to Unity URP quality choices for the migration.

Current reference value:

```ini
[k_horror]
low_spec_mode=false
```

| Godot `low_spec_mode` | Unity URP target | Render Scale | Shadows | Volumetric Fog | Post Processing | Additional Lights |
| --- | --- | ---: | --- | --- | --- | ---: |
| `false` | Development / visual target | `1.0` | Main and additional shadows enabled | Volumetric Fog enabled | Enabled | `8` |
| `true` | Low-spec fallback | `0.8` | Shadows reduced or disabled | Volumetric Fog disabled | Reduced | `2` |

`low_spec_mode=false` is the intended development path for this branch. It preserves PBR materials, readable lantern and moon shadows, fog atmosphere, and the darker Korean horror presentation.

`low_spec_mode=true` should be treated as a future fallback profile: lower render scale, fewer lights, shorter shadow distance, no volumetric fog, and cheaper material/post-processing choices.
