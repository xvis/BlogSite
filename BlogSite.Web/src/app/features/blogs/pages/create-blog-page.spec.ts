import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { of } from 'rxjs';
import { vi } from 'vitest';
import { BlogService } from '../data/blog.service';
import { CreateBlogPage } from './create-blog-page';

describe('CreateBlogPage', () => {
  const blogService = { createBlog: vi.fn() };
  let router: Router;

  beforeEach(async () => {
    blogService.createBlog.mockReset();
    await TestBed.configureTestingModule({
      imports: [CreateBlogPage],
      providers: [provideRouter([]), { provide: BlogService, useValue: blogService }],
    }).compileComponents();
    router = TestBed.inject(Router);
    vi.spyOn(router, 'navigateByUrl').mockResolvedValue(true);
  });

  it('does not publish an invalid form or an article under 1,000 words', () => {
    const fixture = TestBed.createComponent(CreateBlogPage);
    const page = fixture.componentInstance as any;
    page.createForm.setValue({ title: 'A complete thoughtful blog title', category: 'Development and Architecture', article: 'short' });
    page.updateWordCount('short');

    page.submit();

    expect(blogService.createBlog).not.toHaveBeenCalled();
  });

  it('publishes valid content and navigates to the author dashboard', () => {
    blogService.createBlog.mockReturnValue(of({ id: 1 }));
    const fixture = TestBed.createComponent(CreateBlogPage);
    const page = fixture.componentInstance as any;
    const article = Array.from({ length: 1000 }, (_, index) => `word${index}`).join(' ');
    page.createForm.setValue({
      title: 'A complete thoughtful blog title',
      category: 'Development and Architecture',
      article,
    });
    page.updateWordCount(article);

    page.submit();

    expect(blogService.createBlog).toHaveBeenCalledWith(
      'A complete thoughtful blog title', 'Development and Architecture', article,
    );
    expect(router.navigateByUrl).toHaveBeenCalledWith('/my-blogs');
  });
});
