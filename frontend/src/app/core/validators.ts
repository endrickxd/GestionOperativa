import { AbstractControl, ValidationErrors, ValidatorFn } from '@angular/forms';

/** Misma regla que el servidor: 8-100 caracteres con mayúscula, minúscula y número. */
export const passwordFuerte: ValidatorFn = (c: AbstractControl): ValidationErrors | null => {
  const v = (c.value ?? '') as string;
  if (!v) return null; // lo cubre Validators.required
  if (v.length < 8) return { password: 'La contraseña debe tener al menos 8 caracteres.' };
  if (v.length > 100) return { password: 'La contraseña no puede superar 100 caracteres.' };
  if (!/[A-Z]/.test(v)) return { password: 'Debe incluir al menos una mayúscula.' };
  if (!/[a-z]/.test(v)) return { password: 'Debe incluir al menos una minúscula.' };
  if (!/[0-9]/.test(v)) return { password: 'Debe incluir al menos un número.' };
  return null;
};

export const coincide = (a: string, b: string): ValidatorFn => (g: AbstractControl): ValidationErrors | null => {
  const x = g.get(a)?.value;
  const y = g.get(b)?.value;
  return x && y && x !== y ? { coincide: true } : null;
};
