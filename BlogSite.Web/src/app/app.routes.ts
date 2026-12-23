import { Routes } from '@angular/router';
import { BlogSearchPage } from './blog-search-page';
import { CreateBlogPage } from './create-blog-page';
import { HomePage } from './home-page';
import { LoginPage } from './login-page';
import { MyBlogsPage } from './my-blogs-page';
import { RegisterPage } from './register-page';

export const routes: Routes = [
	{ path: '', component: HomePage, title: 'BlogSite | Welcome' },
	{ path: 'login', component: LoginPage, title: 'Sign In | BlogSite' },
	{ path: 'register', component: RegisterPage, title: 'Register | BlogSite' },
	{ path: 'blogs', component: BlogSearchPage, title: 'Explore Articles | BlogSite' },
	{ path: 'my-blogs', component: MyBlogsPage, title: 'My Blogs | BlogSite' },
	{ path: 'create-blog', component: CreateBlogPage, title: 'Create Blog | BlogSite' },
	{ path: '**', redirectTo: '' },
];
