export { cn } from 'cn';

/** Ô chữ của một form, đã cắt khoảng trắng; ô file hoặc không có → rỗng. */
export const formText = (form: FormData, name: string) => {
  const value = form.get(name);
  return typeof value === 'string' ? value.trim() : '';
};
