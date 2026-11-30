# System.Numerics: vectors, quaternions, matrices

`Vector2`, `Vector3`, `Vector4` (`Single` components), `Quaternion` and `Matrix4x4`, with the names and the members of .NET (`core_lib/System/Numerics/`, made by
`tools/gen_vectors.py` and `gen_matrix.py`: the types have the same members; the matrix code is made of a head, a generated body and a tail).

* The vectors: `X Y Z W` (properties: a field of a library type cannot be read by another assembly yet), `Zero`, `One`, `UnitX ...`, `+ - * /`, `Dot`, `Cross`
  (`Vector3`), `Length`, `LengthSquared`, `Normalize`, `Distance`, `Lerp`, `Min`, `Max`, `Clamp`, `Abs`, `SquareRoot`, `Reflect`, `Transform` by a matrix or a quaternion,
  `TransformNormal`, `Equals`, `ToString` (`<1, 2, 3>`).
* `Quaternion`: `CreateFromAxisAngle`, `CreateFromYawPitchRoll`, `CreateFromRotationMatrix`, `Concatenate`, `Conjugate`, `Inverse`, `Slerp`, `Lerp`, `Normalize`, `Length`.
* `Matrix4x4`: the elements by rows `M11 .. M44`, a point is a row that is multiplied by the matrix (`v * M`), the translation is in `M41, M42, M43` (as in .NET).
  `Identity`, `CreateTranslation`, `CreateScale`, `CreateRotationX/Y/Z`, `CreateFromAxisAngle`, `CreateFromQuaternion`, `CreateLookAt`, `CreatePerspectiveFieldOfView`,
  `CreateOrthographic`, `Transpose`, `Invert`, `Determinant`, `Lerp`, `*`, `+`, `-`.
* There is no SIMD: the operations are scalar code (`Vector<T>` and `Vector128` are not there). Checked against the values of known cases (the tests compute the rotation of
  a vector by a quaternion and by the matrix of it and compare them).
