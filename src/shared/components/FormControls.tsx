import {
  Button as HeadlessButton,
  Input as HeadlessInput,
  Select as HeadlessSelect,
  Textarea as HeadlessTextarea,
} from "@headlessui/react";
import { forwardRef } from "react";
import type {
  ButtonHTMLAttributes,
  InputHTMLAttributes,
  SelectHTMLAttributes,
  TextareaHTMLAttributes,
} from "react";

export const Button = forwardRef<
  HTMLButtonElement,
  ButtonHTMLAttributes<HTMLButtonElement>
>(function Button(props, ref) {
  return <HeadlessButton ref={ref} {...(props as object)} />;
});

export const Input = forwardRef<
  HTMLInputElement,
  InputHTMLAttributes<HTMLInputElement> & { invalid?: boolean }
>(function Input(props, ref) {
  return <HeadlessInput ref={ref} {...(props as object)} />;
});

export const Select = forwardRef<
  HTMLSelectElement,
  SelectHTMLAttributes<HTMLSelectElement> & { invalid?: boolean }
>(function Select(props, ref) {
  return <HeadlessSelect ref={ref} {...(props as object)} />;
});

export const Textarea = forwardRef<
  HTMLTextAreaElement,
  TextareaHTMLAttributes<HTMLTextAreaElement> & { invalid?: boolean }
>(function Textarea(props, ref) {
  return <HeadlessTextarea ref={ref} {...(props as object)} />;
});
