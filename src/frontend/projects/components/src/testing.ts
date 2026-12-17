import { Type } from '@angular/core';
import { TestBed } from '@angular/core/testing';

export async function render<T>(component: Type<T>, inputs: Record<string, unknown> = {}) {
  const fixture = TestBed.createComponent(component);
  const update = async (values: Record<string, unknown>) => {
    for (const [key, value] of Object.entries(values)) fixture.componentRef.setInput(key, value);
    await fixture.whenStable();
  };
  await update(inputs);
  return {
    root: fixture.nativeElement as HTMLElement,
    instance: fixture.componentInstance,
    update,
    fixture,
  };
}
