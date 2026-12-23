import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { BlogSearchPage } from './blog-search-page';

describe('BlogSearchPage', () => {
  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [BlogSearchPage],
      providers: [provideHttpClient()],
    }).compileComponents();
  });

  it('should create the blog search page', () => {
    const fixture = TestBed.createComponent(BlogSearchPage);
    expect(fixture.componentInstance).toBeTruthy();
  });

  it('should show the assessment search fields', () => {
    const fixture = TestBed.createComponent(BlogSearchPage);
    fixture.detectChanges();
    const compiled = fixture.nativeElement as HTMLElement;

    expect(compiled.querySelector('#page-title')?.textContent).toContain('Ideas worth');
    expect(compiled.querySelector('input[formControlName="category"]')).toBeTruthy();
    expect(compiled.querySelector('input[formControlName="from"]')).toBeTruthy();
    expect(compiled.querySelector('input[formControlName="to"]')).toBeTruthy();
  });

  it('should require a category before searching', () => {
    const fixture = TestBed.createComponent(BlogSearchPage);
    fixture.detectChanges();
    fixture.componentInstance['search']();
    fixture.detectChanges();

    expect(fixture.nativeElement.querySelector('.field-error')?.textContent).toContain('Enter a category');
  });
});
