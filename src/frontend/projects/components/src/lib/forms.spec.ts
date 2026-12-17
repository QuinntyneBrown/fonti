// L2-055, L2-059
import { Component, signal } from '@angular/core';
import { render } from '../testing';
import {
  FormField,
  TextFieldDirective,
  TextareaDirective,
  SelectDirective,
  Checkbox,
  RadioGroup,
  Switch,
  SettingsForm,
  FormLayoutDirective,
} from '../public-api';

@Component({
  imports: [
    FormField,
    TextFieldDirective,
    TextareaDirective,
    SelectDirective,
    Checkbox,
    RadioGroup,
    Switch,
    SettingsForm,
    FormLayoutDirective,
  ],
  template: `
    <fn-settings-form [busy]="busy()" saved="Saved" (saveRequested)="saves = saves + 1">
      <fieldset>
        <legend>Contact</legend>
        <fn-form-field controlId="contact" label="Contact" help="Email" [error]="error()">
          <input fnTextField name="email" />
        </fn-form-field>
        <fn-form-field controlId="note" label="Note">
          <textarea fnTextarea></textarea>
        </fn-form-field>
        <fn-form-field controlId="model" label="Model">
          <select fnSelect>
            <option>A</option>
          </select>
        </fn-form-field>
      </fieldset>
    </fn-settings-form>
    <form fnFormLayout>
      <fn-checkbox [(checked)]="yes">Enabled</fn-checkbox>
      <fn-switch [(checked)]="yes">Active</fn-switch>
      <fn-radio-group legend="Verdict" name="terms" [options]="options" [(value)]="choice" />
    </form>
  `,
})
class Example {
  busy = signal(false);
  error = signal('Required');
  yes = signal(false);
  saves = 0;
  choice = signal('allow');
  options = [
    { value: 'allow', label: 'Allow' },
    { value: 'deny', label: 'Deny' },
  ];
}
it('associates labels, instructions and current errors without losing input', async () => {
  const { root, instance, fixture } = await render(Example);
  const field = root.querySelector<HTMLInputElement>('#contact')!;
  expect(field.labels?.[0].textContent).toBe('Contact');
  expect(field.getAttribute('aria-invalid')).toBe('true');
  expect(field.getAttribute('aria-describedby')).toBe('contact-help contact-error');
  field.value = 'x';
  instance.error.set('');
  await fixture.whenStable();
  expect(field.hasAttribute('aria-invalid')).toBe(false);
  expect(field.getAttribute('aria-describedby')).toBe('contact-help');
  expect(field.value).toBe('x');
  expect(root.querySelector('textarea.textarea#note')).toBeTruthy();
  expect(root.querySelector('select.select#model')).toBeTruthy();
});
it('emits save once and suppresses a busy resubmit', async () => {
  const { root, instance, fixture } = await render(Example);
  const form = root.querySelector('form.form-col')!;
  expect(root.querySelector('.saved-note')?.textContent).toContain('Saved');
  form.dispatchEvent(new Event('submit'));
  instance.busy.set(true);
  await fixture.whenStable();
  form.dispatchEvent(new Event('submit'));
  expect(instance.saves).toBe(1);
  expect(form.querySelector('button:disabled')).toBeTruthy();
});
it('supports native radio and checkbox selection and two-way switch updates', async () => {
  const { root, instance, fixture } = await render(Example);
  root.querySelector<HTMLInputElement>('.stack input[type=checkbox]')!.click();
  await fixture.whenStable();
  const toggle = root.querySelector<HTMLInputElement>('[role=switch]')!;
  expect(toggle.checked).toBe(true);
  toggle.click();
  root.querySelector<HTMLInputElement>('input[value=deny]')!.click();
  await fixture.whenStable();
  expect(instance.yes()).toBe(false);
  expect(instance.choice()).toBe('deny');
  expect(root.querySelectorAll('input[type=radio]:checked')).toHaveLength(1);
});

import * as ui from '../public-api';
@Component({
  imports: [ui.TextField, ui.Textarea, ui.Select, ui.FormLayout],
  template: `
    <fn-form-layout (submitted)="submitted = true">
      <fn-text-field label="Contact" controlId="url" [(value)]="text" help="A URL" required />
      <fn-textarea label="Reason" controlId="reason" [(value)]="text" error="Too short" />
      <fn-select label="State" controlId="state" [options]="options" [(value)]="choice" />
      <button actions type="submit">Save</button>
    </fn-form-layout>
  `,
})
class FieldExample {
  text = signal('');
  choice = signal('a');
  submitted = false;
  options = [
    { label: 'All', value: 'a' },
    { label: 'Failed', value: 'f' },
  ];
}
it('offers labelled standalone fields and emits changes through the form layout', async () => {
  const { root, instance, fixture } = await render(FieldExample);
  const contact = root.querySelector<HTMLInputElement>('#url')!;
  expect(contact.required).toBe(true);
  contact.value = 'hello';
  contact.dispatchEvent(new Event('input'));
  await fixture.whenStable();
  const reason = root.querySelector<HTMLTextAreaElement>('#reason')!;
  expect(reason.value).toBe('hello');
  expect(reason.getAttribute('aria-invalid')).toBe('true');
  reason.value = 'update';
  reason.dispatchEvent(new Event('input'));
  const state = root.querySelector<HTMLSelectElement>('#state')!;
  state.value = 'f';
  state.dispatchEvent(new Event('change'));
  await fixture.whenStable();
  expect(instance.choice()).toBe('f');
  expect(contact.value).toBe('update');
  root.querySelector<HTMLButtonElement>('.form-actions button')!.click();
  expect(instance.submitted).toBe(true);
});
