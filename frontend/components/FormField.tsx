import type { ReactNode } from "react";

/**
 * Wraps one form control with its label and, below it, either a hint or an error.
 *
 * Only one of the two ever shows: an error replaces the hint, so the row never grows
 * and shifts the rest of the form. htmlFor ties the label to the input, so clicking
 * the label focuses the field and screen readers announce them together.
 */
export function FormField({
  label,
  htmlFor,
  error,
  hint,
  children
}: {
  label: string;
  htmlFor?: string;
  error?: string;
  hint?: string;
  children: ReactNode;
}) {
  return (
    <div className="space-y-1.5">
      <label htmlFor={htmlFor} className="block text-sm font-medium text-slate-700">
        {label}
      </label>
      {children}
      {hint && !error && <p className="text-xs text-slate-400">{hint}</p>}
      {error && <p className="text-xs text-rose-600">{error}</p>}
    </div>
  );
}

// One shared class string for inputs, selects and textareas, so every control in the
// app has identical borders, padding and focus ring.
const baseControl =
  "block w-full rounded-md border-0 px-3 py-2 text-sm text-slate-900 shadow-sm ring-1 ring-inset ring-slate-300 placeholder:text-slate-400 focus:ring-2 focus:ring-inset focus:ring-brand-600";

export const inputClass = baseControl;
export const selectClass = baseControl;
// Textareas get the same look plus a sensible minimum height.
export const textareaClass = `${baseControl} min-h-[120px]`;
