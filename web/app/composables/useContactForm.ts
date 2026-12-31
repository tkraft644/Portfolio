import type { SiteContact } from '~/utils/contact';

let source: HTMLElement | null = null;

export function useContactForm() {
  const contact = useState<SiteContact>('site-contact', () => ({ email: '', formEnabled: false }));
  const open = useState('contact-form-open', () => false);
  const { t } = useLang();
  const mailLink = computed(() => `mailto:${contact.value.email}?subject=${encodeURIComponent(t('Contact.MailSubject'))}`);

  function show(from: EventTarget | null) {
    source = from instanceof HTMLElement ? from : null;
    open.value = true;
  }

  return { contact, open, mailLink, show, origin: () => source };
}
